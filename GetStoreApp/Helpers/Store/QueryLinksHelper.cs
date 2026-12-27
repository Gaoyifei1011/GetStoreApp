using GetStoreApp.Helpers.Root;
using GetStoreApp.Models;
using GetStoreApp.Services.Root;
using GetStoreApp.Services.Settings;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Runtime.InteropServices.Marshalling;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Windows.Data.Json;
using Windows.Data.Xml.Dom;
using Windows.Foundation.Diagnostics;
using Windows.Web.Http;

namespace GetStoreApp.Helpers.Store
{
    /// <summary>
    /// 查询链接辅助类
    /// </summary>
    internal static class QueryLinksHelper
    {
        private static readonly string userAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/149.0.0.0 Safari/537.36 Edg/149.0.0.0";
        private static readonly Uri cookieUri = new("https://fe3.delivery.mp.microsoft.com/ClientWebService/client.asmx");
        private static readonly Uri fileListXmlUri = new("https://fe3.delivery.mp.microsoft.com/ClientWebService/client.asmx");
        private static readonly Uri urlUri = new("https://fe3.delivery.mp.microsoft.com/ClientWebService/client.asmx/secured");

        /// <summary>
        /// 解析输入框输入的字符串
        /// </summary>
        internal static string ParseRequestContent(string requestContent)
        {
            if (string.IsNullOrEmpty(requestContent))
            {
                return string.Empty;
            }

            requestContent = requestContent.Trim();
            // 先去掉查询串和片段，再处理末尾斜杠。参数值本身可能含有路径分隔符，
            // 先按斜杠拆分会把参数的一部分当成产品 ID。
            int suffix = requestContent.IndexOfAny(['?', '#']);
            if (suffix >= 0)
            {
                requestContent = requestContent[..suffix];
            }
            requestContent = requestContent.TrimEnd('/');
            return requestContent[(requestContent.LastIndexOf('/') + 1)..];
        }

        /// <summary>
        /// 获取微软商店服务器储存在用户本地终端上的数据
        /// </summary>
        internal static async Task<string> GetCookieAsync()
        {
            string cookieResult = string.Empty;

            try
            {
                byte[] cookieByteArray = ResourceService.GetEmbeddedData("Files/Assets/Embed/cookie.xml");

                HttpStringContent httpStringContent = new(Encoding.UTF8.GetString(cookieByteArray), Windows.Storage.Streams.UnicodeEncoding.Utf8);
                httpStringContent.TryComputeLength(out ulong length);
                httpStringContent.Headers.Expires = DateTimeOffset.Now;
                httpStringContent.Headers.ContentType = new("application/soap+xml");
                httpStringContent.Headers.ContentLength = length;
                httpStringContent.Headers.ContentType.CharSet = "utf-8";

                // 默认超时时间是 20 秒
                HttpClient httpClient = new();
                httpClient.DefaultRequestHeaders.UserAgent.TryParseAdd(userAgent);
                httpClient.DefaultRequestHeaders.Referer = cookieUri;
                httpClient.DefaultRequestHeaders.TryAppendWithoutValidation("Origin", cookieUri.GetLeftPart(UriPartial.Authority));

                HttpRequestResult httpRequestResult = await httpClient.TryPostAsync(cookieUri, httpStringContent);
                httpClient.Dispose();

                // 请求成功
                if (httpRequestResult.Succeeded && httpRequestResult.ResponseMessage.IsSuccessStatusCode)
                {
                    Dictionary<string, string> responseDict = new()
                    {
                        { "Status code", Convert.ToString(httpRequestResult.ResponseMessage.StatusCode) },
                        { "Headers", httpRequestResult.ResponseMessage.Headers is null ? string.Empty : Convert.ToString(httpRequestResult.ResponseMessage.Headers).Replace('\r', ' ').Replace('\n', ' ') },
                        { "Response message:", httpRequestResult.ResponseMessage.RequestMessage is null ? string.Empty : Convert.ToString(httpRequestResult.ResponseMessage.RequestMessage).Replace('\r', ' ').Replace('\n', ' ') }
                    };

                    LogService.WriteLog(LoggingLevel.Information, nameof(GetStoreApp), nameof(QueryLinksHelper), nameof(GetCookieAsync), 1, responseDict);
                    string responseString = await httpRequestResult.ResponseMessage.Content.ReadAsStringAsync();

                    if (!string.IsNullOrEmpty(responseString))
                    {
                        XmlDocument responseStringDocument = new();
                        responseStringDocument.LoadXml(responseString);

                        XmlNodeList encryptedDataList = responseStringDocument.GetElementsByTagName("EncryptedData");
                        if (encryptedDataList.Count > 0)
                        {
                            cookieResult = encryptedDataList[0].InnerText;
                        }
                    }
                }
                // 请求失败
                else
                {
                    LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(QueryLinksHelper), nameof(GetCookieAsync), 2, httpRequestResult.ExtendedError);
                }

                httpRequestResult.Dispose();
            }
            // 其他异常
            catch (Exception e)
            {
                LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(QueryLinksHelper), nameof(GetCookieAsync), 3, e);
            }

            return cookieResult;
        }

        /// <summary>
        /// 获取应用信息
        /// </summary>
        /// <param name="productId">应用的产品 ID</param>
        /// <returns>打包应用：有，非打包应用：无</returns>
        internal static async Task<(bool, AppInfoModel)> GetAppInformationAsync(string productId)
        {
            bool requestResult = false;
            AppInfoModel appInfo = new();

            try
            {
                string categoryIDAPI = string.Format("https://storeedgefd.dsx.mp.microsoft.com/v9.0/products/{0}?market={1}&locale={2}&deviceFamily=Windows.Desktop", productId, StoreRegionService.StoreRegion.CodeTwoLetter, LanguageService.AppLanguage.Key);
                Uri categoryIDAPIUri = new(categoryIDAPI);

                // 默认超时时间是 20 秒
                HttpClient httpClient = new();
                httpClient.DefaultRequestHeaders.UserAgent.TryParseAdd(userAgent);
                httpClient.DefaultRequestHeaders.Referer = categoryIDAPIUri;
                httpClient.DefaultRequestHeaders.TryAppendWithoutValidation("Origin", categoryIDAPIUri.GetLeftPart(UriPartial.Authority));

                HttpRequestResult httpRequestResult = await httpClient.TryGetAsync(categoryIDAPIUri);
                httpClient.Dispose();

                // 请求成功
                if (httpRequestResult.Succeeded && httpRequestResult.ResponseMessage.IsSuccessStatusCode)
                {
                    requestResult = true;
                    Dictionary<string, string> responseDict = new()
                    {
                        { "Status code", Convert.ToString(httpRequestResult.ResponseMessage.StatusCode) },
                        { "Headers", httpRequestResult.ResponseMessage.Headers is null ? string.Empty : Convert.ToString(httpRequestResult.ResponseMessage.Headers).Replace('\r', ' ').Replace('\n', ' ') },
                        { "Response message:", httpRequestResult.ResponseMessage.RequestMessage is null ? string.Empty : Convert.ToString(httpRequestResult.ResponseMessage.RequestMessage).Replace('\r', ' ').Replace('\n', ' ') }
                    };

                    LogService.WriteLog(LoggingLevel.Information, nameof(GetStoreApp), nameof(QueryLinksHelper), nameof(GetAppInformationAsync), 1, responseDict);
                    string responseString = await httpRequestResult.ResponseMessage.Content.ReadAsStringAsync();

                    if (JsonObject.TryParse(responseString, out JsonObject responseStringObject) &&
                        responseStringObject.TryGetValue("Payload", out IJsonValue payloadValue) &&
                        payloadValue.ValueType is JsonValueType.Object)
                    {
                        JsonObject payLoadObject = payloadValue.GetObject();
                        appInfo.Name = payLoadObject.TryGetValue("Title", out IJsonValue titleJsonValue) && titleJsonValue.ValueType is JsonValueType.String ? titleJsonValue.GetString() : string.Empty;
                        appInfo.Publisher = payLoadObject.TryGetValue("PublisherName", out IJsonValue publisherNameJsonValue) && publisherNameJsonValue.ValueType is JsonValueType.String ? publisherNameJsonValue.GetString() : string.Empty;
                        appInfo.Description = payLoadObject.TryGetValue("Description", out IJsonValue descriptionJsonValue) && descriptionJsonValue.ValueType is JsonValueType.String ? descriptionJsonValue.GetString() : string.Empty;
                        appInfo.ProductID = productId;

                        if (payLoadObject.TryGetValue("Skus", out IJsonValue skusJsonValue) &&
                            skusJsonValue.ValueType is JsonValueType.Array)
                        {
                            JsonArray skusArray = skusJsonValue.GetArray();
                            if (skusArray.Count > 0)
                            {
                                JsonObject jsonObject = skusArray.GetObjectAt(0);
                                if (jsonObject.TryGetValue("FulfillmentData", out IJsonValue jsonValue) && jsonValue.ValueType is JsonValueType.String)
                                {
                                    string fulfillmentData = jsonValue.GetString();
                                    if (JsonObject.TryParse(fulfillmentData, out JsonObject fulfillmentDataObject) &&
                                        fulfillmentDataObject.TryGetValue("WuCategoryId", out IJsonValue wuCategordIdJsonValue) &&
                                        wuCategordIdJsonValue.ValueType is JsonValueType.String)
                                    {
                                        appInfo.CategoryID = wuCategordIdJsonValue.GetString();
                                    }
                                }
                            }
                        }
                    }
                }
                // 请求失败
                else
                {
                    LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(QueryLinksHelper), nameof(GetAppInformationAsync), 2, httpRequestResult.ExtendedError);
                }

                httpRequestResult.Dispose();
            }
            // 其他异常
            catch (Exception e)
            {
                LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(QueryLinksHelper), nameof(GetAppInformationAsync), 3, e);
            }

            return ValueTuple.Create(requestResult, appInfo);
        }

        /// <summary>
        /// 获取文件信息字符串
        /// </summary>
        /// <param name="cookie">cookie 数据</param>
        /// <param name="categoryId">category ID</param>
        /// <param name="ring">通道</param>
        /// <returns>文件信息的字符串</returns>
        internal static async Task<string> GetFileListXmlAsync(string cookie, string categoryId, string ring)
        {
            string fileListXmlResult = string.Empty;

            if (!string.IsNullOrEmpty(cookie) && !string.IsNullOrEmpty(categoryId) && !string.IsNullOrEmpty(ring))
            {
                try
                {
                    byte[] wubyteArray = ResourceService.GetEmbeddedData("Files/Assets/Embed/wu.xml");
                    string fileListXml = Encoding.UTF8.GetString(wubyteArray).Replace("{1}", cookie).Replace("{2}", categoryId).Replace("{3}", ring);

                    HttpStringContent httpStringContent = new(fileListXml, Windows.Storage.Streams.UnicodeEncoding.Utf8);
                    httpStringContent.TryComputeLength(out ulong length);
                    httpStringContent.Headers.Expires = DateTimeOffset.Now;
                    httpStringContent.Headers.ContentType = new("application/soap+xml");
                    httpStringContent.Headers.ContentLength = length;
                    httpStringContent.Headers.ContentType.CharSet = "utf-8";

                    // 默认超时时间是 20 秒
                    HttpClient httpClient = new();
                    httpClient.DefaultRequestHeaders.UserAgent.TryParseAdd(userAgent);
                    httpClient.DefaultRequestHeaders.Referer = fileListXmlUri;
                    httpClient.DefaultRequestHeaders.TryAppendWithoutValidation("Origin", fileListXmlUri.GetLeftPart(UriPartial.Authority));

                    HttpRequestResult httpRequestResult = await httpClient.TryPostAsync(fileListXmlUri, httpStringContent);
                    httpClient.Dispose();

                    // 请求成功
                    if (httpRequestResult.Succeeded && httpRequestResult.ResponseMessage.IsSuccessStatusCode)
                    {
                        Dictionary<string, string> responseDict = new()
                        {
                            { "Status code", Convert.ToString(httpRequestResult.ResponseMessage.StatusCode) },
                            { "Headers", httpRequestResult.ResponseMessage.Headers is null ? string.Empty : Convert.ToString(httpRequestResult.ResponseMessage.Headers).Replace('\r', ' ').Replace('\n', ' ') },
                            { "Response message:", httpRequestResult.ResponseMessage.RequestMessage is null ? string.Empty : Convert.ToString(httpRequestResult.ResponseMessage.RequestMessage).Replace('\r', ' ').Replace('\n', ' ') }
                        };

                        LogService.WriteLog(LoggingLevel.Information, nameof(GetStoreApp), nameof(QueryLinksHelper), nameof(GetFileListXmlAsync), 1, responseDict);
                        string responseString = await httpRequestResult.ResponseMessage.Content.ReadAsStringAsync();
                        fileListXmlResult = responseString.Replace("&lt;", "<").Replace("&gt;", ">");
                    }
                    // 请求失败
                    else
                    {
                        LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(QueryLinksHelper), nameof(GetFileListXmlAsync), 2, httpRequestResult.ExtendedError);
                    }

                    httpRequestResult.Dispose();
                }
                // 其他异常
                catch (Exception e)
                {
                    LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(QueryLinksHelper), nameof(GetFileListXmlAsync), 3, e);
                }
            }

            return fileListXmlResult;
        }

        /// <summary>
        /// 获取商店应用安装包
        /// </summary>
        /// <param name="fileListXml">文件信息的字符串</param>
        /// <param name="ring">通道</param>
        /// <returns>带解析后文件信息的列表</returns>
        internal static async Task<ReadOnlyCollection<QueryLinksResultModel>> GetAppxPackageAsync(string fileListXml, string ring)
        {
            List<QueryLinksResultModel> appxPackageList = [];

            if (!string.IsNullOrEmpty(fileListXml) && !string.IsNullOrEmpty(ring))
            {
                try
                {
                    XmlDocument fileListDocument = new();
                    fileListDocument.LoadXml(fileListXml);

                    Dictionary<string, (string extension, string size, string digest)> appxPackagesInfoDict = [];
                    if (fileListDocument.GetElementsByTagName("File") is XmlNodeList fileList && fileList.Count > 0)
                    {
                        foreach (IXmlNode fileNode in fileList)
                        {
                            if (fileNode.Attributes.GetNamedItem("InstallerSpecificIdentifier") is IXmlNode installerSpecificIdentifierNode)
                            {
                                string name = installerSpecificIdentifierNode.InnerText;
                                string extension = System.IO.Path.GetExtension(fileNode.Attributes.GetNamedItem("FileName")?.InnerText);
                                string size = fileNode.Attributes.GetNamedItem("Size")?.InnerText;
                                string digest = fileNode.Attributes.GetNamedItem("Digest")?.InnerText;
                                if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(extension) || string.IsNullOrEmpty(digest))
                                {
                                    continue;
                                }

                                if (!appxPackagesInfoDict.ContainsKey(name))
                                {
                                    appxPackagesInfoDict.TryAdd(name, ValueTuple.Create(extension, size, digest));
                                }
                            }
                        }
                    }

                    Lock appxPackagesLock = new();
                    XmlNodeList securedFragmentList = fileListDocument.DocumentElement.GetElementsByTagName("SecuredFragment");
                    List<Task> taskList = [];

                    foreach (IXmlNode securedFragmentNode in securedFragmentList)
                    {
                        IXmlNode securedFragmentCloneNode = securedFragmentNode;
                        taskList.Add(Task.Run(async () =>
                        {
                            IXmlNode xmlNode = securedFragmentCloneNode.ParentNode?.ParentNode;

                            if (xmlNode.GetElementsByName("ApplicabilityRules").GetElementsByName("Metadata").GetElementsByName("AppxPackageMetadata").GetElementsByName("AppxMetadata")?.Attributes?.GetNamedItem("PackageMoniker") is IXmlNode packageMonikerNode)
                            {
                                string name = packageMonikerNode.InnerText;

                                if (appxPackagesInfoDict.TryGetValue(name, out (string extension, string size, string digest) value))
                                {
                                    string fileName = name + value.extension;
                                    string fileSize = value.size;
                                    string digest = value.digest;
                                    IXmlNode identity = xmlNode.GetElementsByName("UpdateIdentity");
                                    string revisionNumber = identity?.Attributes?.GetNamedItem("RevisionNumber")?.InnerText;
                                    string updateID = identity?.Attributes?.GetNamedItem("UpdateID")?.InnerText;
                                    if (string.IsNullOrEmpty(revisionNumber) || string.IsNullOrEmpty(updateID))
                                    {
                                        return;
                                    }
                                    string uri = await GetAppxUrlAsync(updateID, revisionNumber, ring, digest);
                                    string fileSizeString = VolumeSizeHelper.ConvertVolumeSizeToString(double.TryParse(fileSize, out double size) ? size : 0);

                                    appxPackagesLock.Enter();

                                    try
                                    {
                                        appxPackageList.Add(new()
                                        {
                                            FileName = fileName,
                                            FileLink = uri,
                                            FileSize = fileSizeString
                                        });
                                    }
                                    catch (Exception e)
                                    {
                                        ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
                                    }
                                    finally
                                    {
                                        appxPackagesLock.Exit();
                                    }
                                }
                            }
                        }));
                    }

                    await Task.WhenAll(taskList);
                }
                catch (Exception e)
                {
                    LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(QueryLinksHelper), nameof(GetAppxPackageAsync), 1, e);
                }
            }

            return appxPackageList.AsReadOnly();
        }

        /// <summary>
        /// 获取商店应用安装包对应的下载链接
        /// </summary>
        /// <returns>商店应用安装包对应的下载链接</returns>
        private static async Task<string> GetAppxUrlAsync(string updateID, string revisionNumber, string ring, string digest)
        {
            string urlResult = string.Empty;

            if (!string.IsNullOrEmpty(updateID) && !string.IsNullOrEmpty(revisionNumber) && !string.IsNullOrEmpty(ring))
            {
                try
                {
                    byte[] urlbyteArray = ResourceService.GetEmbeddedData("Files/Assets/Embed/url.xml");
                    string url = Encoding.UTF8.GetString(ResourceService.GetEmbeddedData("Files/Assets/Embed/url.xml")).Replace("{1}", updateID).Replace("{2}", revisionNumber).Replace("{3}", ring);

                    HttpStringContent httpStringContent = new(url, Windows.Storage.Streams.UnicodeEncoding.Utf8);
                    httpStringContent.TryComputeLength(out ulong length);
                    httpStringContent.Headers.Expires = DateTimeOffset.Now;
                    httpStringContent.Headers.ContentType = new("application/soap+xml");
                    httpStringContent.Headers.ContentLength = length;
                    httpStringContent.Headers.ContentType.CharSet = "utf-8";

                    // 默认超时时间是 20 秒
                    HttpClient httpClient = new();
                    httpClient.DefaultRequestHeaders.UserAgent.TryParseAdd(userAgent);
                    httpClient.DefaultRequestHeaders.Referer = urlUri;
                    httpClient.DefaultRequestHeaders.TryAppendWithoutValidation("Origin", urlUri.GetLeftPart(UriPartial.Authority));

                    HttpRequestResult httpRequestResult = await httpClient.TryPostAsync(urlUri, httpStringContent);
                    httpClient.Dispose();

                    // 请求成功
                    if (httpRequestResult.Succeeded && httpRequestResult.ResponseMessage.IsSuccessStatusCode)
                    {
                        Dictionary<string, string> responseDict = new()
                        {
                            { "Status code", Convert.ToString(httpRequestResult.ResponseMessage.StatusCode) },
                            { "Headers", httpRequestResult.ResponseMessage.Headers is null ? string.Empty : Convert.ToString(httpRequestResult.ResponseMessage.Headers).Replace('\r', ' ').Replace('\n', ' ') },
                            { "Response message:", httpRequestResult.ResponseMessage.RequestMessage is null ? string.Empty : Convert.ToString(httpRequestResult.ResponseMessage.RequestMessage).Replace('\r', ' ').Replace('\n', ' ') }
                        };

                        LogService.WriteLog(LoggingLevel.Information, nameof(GetStoreApp), nameof(QueryLinksHelper), nameof(GetAppxUrlAsync), 1, responseDict);
                        string responseString = await httpRequestResult.ResponseMessage.Content.ReadAsStringAsync();

                        if (!string.IsNullOrEmpty(responseString))
                        {
                            XmlDocument responseStringDocument = new();
                            responseStringDocument.LoadXml(responseString);

                            XmlNodeList fileLocationList = responseStringDocument.DocumentElement.GetElementsByTagName("FileLocation");

                            foreach (IXmlNode fileLocationNode in fileLocationList)
                            {
                                if (string.Equals(fileLocationNode.GetElementsByName("FileDigest").InnerText, digest))
                                {
                                    urlResult = fileLocationNode.GetElementsByName("Url").InnerText;
                                    break;
                                }
                            }
                        }
                    }
                    // 请求失败
                    else
                    {
                        LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(QueryLinksHelper), nameof(GetAppxUrlAsync), 2, httpRequestResult.ExtendedError);
                    }

                    httpRequestResult.Dispose();
                }
                // 其他异常
                catch (Exception e)
                {
                    LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(QueryLinksHelper), nameof(GetAppxUrlAsync), 3, e);
                }
            }

            return urlResult;
        }

        /// <summary>
        /// 获取非商店应用的安装包
        /// </summary>
        /// <param name="productId">产品 ID</param>
        /// <returns>带解析后文件信息的列表</returns>
        internal static async Task<ReadOnlyCollection<QueryLinksResultModel>> GetNonAppxPackageAsync(string productId)
        {
            List<QueryLinksResultModel> nonAppxPackageList = [];

            if (!string.IsNullOrEmpty(productId))
            {
                try
                {
                    string url = string.Format("https://storeedgefd.dsx.mp.microsoft.com/v9.0/packageManifests/{0}?market={1}", productId, StoreRegionService.StoreRegion.CodeTwoLetter);
                    Uri urlUri = new(url);

                    // 默认超时时间是 20 秒
                    HttpClient httpClient = new();
                    httpClient.DefaultRequestHeaders.UserAgent.TryParseAdd(userAgent);
                    httpClient.DefaultRequestHeaders.Referer = urlUri;
                    httpClient.DefaultRequestHeaders.TryAppendWithoutValidation("Origin", urlUri.GetLeftPart(UriPartial.Authority));

                    HttpRequestResult httpRequestResult = await httpClient.TryGetAsync(urlUri);
                    httpClient.Dispose();

                    // 请求成功
                    if (httpRequestResult.Succeeded && httpRequestResult.ResponseMessage.IsSuccessStatusCode)
                    {
                        Dictionary<string, string> responseDict = new()
                        {
                            { "Status code", Convert.ToString(httpRequestResult.ResponseMessage.StatusCode) },
                            { "Headers", httpRequestResult.ResponseMessage.Headers is null ? string.Empty : Convert.ToString(httpRequestResult.ResponseMessage.Headers).Replace('\r', ' ').Replace('\n', ' ') },
                            { "Response message:", httpRequestResult.ResponseMessage.RequestMessage is null ? string.Empty : Convert.ToString(httpRequestResult.ResponseMessage.RequestMessage).Replace('\r', ' ').Replace('\n', ' ') }
                        };

                        LogService.WriteLog(LoggingLevel.Information, nameof(GetStoreApp), nameof(QueryLinksHelper), nameof(GetNonAppxPackageAsync), 1, responseDict);
                        string responseString = await httpRequestResult.ResponseMessage.Content.ReadAsStringAsync();

                        if (JsonObject.TryParse(responseString, out JsonObject responseStringObject) &&
                            responseStringObject.TryGetValue("Data", out IJsonValue dataJsonValue) &&
                            dataJsonValue.ValueType is JsonValueType.Object)
                        {
                            JsonObject dataObject = dataJsonValue.GetObject();
                            if (dataObject.TryGetValue("Versions", out IJsonValue versionsJsonValue) &&
                                versionsJsonValue.ValueType is JsonValueType.Array)
                            {
                                JsonArray versionsArray = versionsJsonValue.GetArray();
                                if (versionsArray.Count > 0 && versionsArray[0].ValueType is JsonValueType.Object)
                                {
                                    JsonObject versionsObject = versionsArray[0].GetObject();
                                    JsonObject defaultLocaleObject = versionsObject is not null && versionsObject.TryGetValue("DefaultLocale", out IJsonValue defaultLocaleJsonValue) && defaultLocaleJsonValue.ValueType is JsonValueType.Object ? defaultLocaleJsonValue.GetObject() : null;
                                    JsonArray installersArray = versionsObject is not null && versionsObject.TryGetValue("Installers", out IJsonValue installersJsonValue) && installersJsonValue.ValueType is JsonValueType.Array ? installersJsonValue.GetArray() : null;
                                    string packageName = defaultLocaleObject is not null && defaultLocaleObject.TryGetValue("PackageName", out IJsonValue packageNameJsonValue) && packageNameJsonValue.ValueType is JsonValueType.String ? packageNameJsonValue.GetString() : null;
                                    string packageVersion = versionsObject is not null && versionsObject.TryGetValue("PackageVersion", out IJsonValue packageVersionJsonValue) && packageVersionJsonValue.ValueType is JsonValueType.String ? packageVersionJsonValue.GetString() : string.Empty;

                                    Lock nonAppxPackagesLock = new();
                                    List<Task> taskList = [];

                                    foreach (IJsonValue installer in installersArray)
                                    {
                                        taskList.Add(Task.Run(async () =>
                                        {
                                            if (installer.ValueType is JsonValueType.Object && installer.GetObject() is JsonObject installerObject)
                                            {
                                                string scope = installerObject.TryGetValue("Scope", out IJsonValue scopeJsonValue) && scopeJsonValue.ValueType is JsonValueType.String ? scopeJsonValue.GetString() : string.Empty;
                                                string architecture = installerObject.TryGetValue("Architecture", out IJsonValue architectureJsonValue) && architectureJsonValue.ValueType is JsonValueType.String ? architectureJsonValue.GetString() : string.Empty;
                                                string installerLocale = installerObject.TryGetValue("InstallerLocale", out IJsonValue installerLocaleJsonValue) && installerLocaleJsonValue.ValueType is JsonValueType.String ? installerLocaleJsonValue.GetString() : string.Empty;
                                                string installerType = installerObject.TryGetValue("InstallerType", out IJsonValue installerTypeJsonValue) && installerTypeJsonValue.ValueType is JsonValueType.String ? installerTypeJsonValue.GetString() : string.Empty;
                                                string installerUrl = installerObject.TryGetValue("InstallerUrl", out IJsonValue installerUrlJsonValue) && installerUrlJsonValue.ValueType is JsonValueType.String ? installerUrlJsonValue.GetString() : string.Empty;
                                                string fileSize = await GetNonAppxPackageFileSizeAsync(installerUrl);
                                                string fileSizeString = VolumeSizeHelper.ConvertVolumeSizeToString(double.TryParse(fileSize, out double size) ? size : 0);

                                                List<string> fileNameStringList = [];
                                                if (!string.IsNullOrEmpty(packageName)) fileNameStringList.Add(packageName);
                                                if (!string.IsNullOrEmpty(packageVersion)) fileNameStringList.Add(packageVersion);
                                                if (!string.IsNullOrEmpty(scope)) fileNameStringList.Add(scope);
                                                if (!string.IsNullOrEmpty(architecture)) fileNameStringList.Add(architecture);
                                                if (!string.IsNullOrEmpty(installerLocale)) fileNameStringList.Add(installerLocale);
                                                string fileNameString = string.Join('_', fileNameStringList);
                                                string fileName = !string.IsNullOrEmpty(installerType) ? string.Format("{0}.{1}", fileNameString, installerType) : fileNameString;

                                                if (!string.IsNullOrEmpty(installerUrl))
                                                {
                                                    nonAppxPackagesLock.Enter();

                                                    try
                                                    {
                                                        nonAppxPackageList.Add(new()
                                                        {
                                                            FileName = fileName,
                                                            FileLink = installerUrl,
                                                            FileSize = fileSizeString
                                                        });
                                                    }
                                                    catch (Exception e)
                                                    {
                                                        ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
                                                    }
                                                    finally
                                                    {
                                                        nonAppxPackagesLock.Exit();
                                                    }
                                                }
                                            }
                                        }));
                                    }

                                    await Task.WhenAll(taskList);
                                }
                            }
                        }
                    }
                    // 请求失败
                    else
                    {
                        LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(QueryLinksHelper), nameof(GetNonAppxPackageAsync), 2, httpRequestResult.ExtendedError);
                    }

                    httpRequestResult.Dispose();
                }
                // 其他异常
                catch (Exception e)
                {
                    LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(QueryLinksHelper), nameof(GetNonAppxPackageAsync), 3, e);
                }
            }

            return nonAppxPackageList.AsReadOnly();
        }

        /// <summary>
        /// 获取非商店应用下载文件的大小
        /// </summary>
        private static async Task<string> GetNonAppxPackageFileSizeAsync(string url)
        {
            string fileSizeResult = "0";

            if (!string.IsNullOrEmpty(url))
            {
                try
                {
                    Uri urlUri = new(url);

                    // 默认超时时间是 20 秒
                    HttpClient httpClient = new();
                    HttpRequestMessage httpRequestMessage = new(HttpMethod.Head, urlUri);
                    httpRequestMessage.Headers.UserAgent.TryParseAdd(userAgent);
                    httpRequestMessage.Headers.Referer = urlUri;
                    httpRequestMessage.Headers.TryAppendWithoutValidation("Origin", urlUri.GetLeftPart(UriPartial.Authority));

                    HttpRequestResult httpRequestResult = await httpClient.TrySendRequestAsync(httpRequestMessage);
                    httpClient.Dispose();

                    // 请求成功
                    if (httpRequestResult.Succeeded && httpRequestResult.ResponseMessage.IsSuccessStatusCode)
                    {
                        Dictionary<string, string> responseDict = new()
                        {
                            { "Status code", Convert.ToString(httpRequestResult.ResponseMessage.StatusCode) },
                            { "Headers", httpRequestResult.ResponseMessage.Headers is null ? string.Empty : Convert.ToString(httpRequestResult.ResponseMessage.Headers).Replace('\r', ' ').Replace('\n', ' ') },
                            { "Response message:", httpRequestResult.ResponseMessage.RequestMessage is null ? string.Empty : Convert.ToString(httpRequestResult.ResponseMessage.RequestMessage).Replace('\r', ' ').Replace('\n', ' ') }
                        };

                        LogService.WriteLog(LoggingLevel.Information, nameof(GetStoreApp), nameof(QueryLinksHelper), nameof(GetNonAppxPackageFileSizeAsync), 1, responseDict);
                        fileSizeResult = Convert.ToString(httpRequestResult.ResponseMessage.Content.Headers.ContentLength);
                    }
                    // 请求失败
                    else
                    {
                        LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(QueryLinksHelper), nameof(GetNonAppxPackageFileSizeAsync), 2, httpRequestResult.ExtendedError);
                    }

                    httpRequestResult.Dispose();
                }

                // 其他异常
                catch (Exception e)
                {
                    LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(QueryLinksHelper), nameof(GetNonAppxPackageFileSizeAsync), 3, e);
                }
            }

            return fileSizeResult;
        }

        private static IXmlNode GetElementsByName(this IXmlNode xmlNode, string name)
        {
            // 逐层查找 XML 元素时，上一级节点可能缺失。继续返回空值，让调用方判断条目是否完整。
            if (xmlNode is null)
            {
                return default;
            }

            foreach (IXmlNode node in xmlNode.ChildNodes)
            {
                if (string.Equals(node.NodeName, name))
                {
                    return node;
                }
            }

            return default;
        }
    }
}
