using GetStoreApp.Extensions.DataType.Classes;
using GetStoreApp.Helpers.Root;
using GetStoreApp.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Text.RegularExpressions;

namespace GetStoreApp.Helpers.Store
{
    /// <summary>
    /// 网页解析辅助类
    /// </summary>
    internal static partial class HtmlParseHelper
    {
        private static string parseContent = string.Empty;

        [GeneratedRegex("""<i>(.*?)<\/i>""", RegexOptions.IgnoreCase | RegexOptions.Compiled, "en-US")]
        private static partial Regex CIDRegex { get; }

        // 部分响应会在链接单元格后多写一个结束标签。用可选的非捕获组兼容两种结构，
        // 避免改变后续提取链接、文件名、哈希和大小时使用的分组序号。
        [GeneratedRegex("""<tr\sstyle=\\?"background-color:rgba\(\d{3},\s\d{3},\s\d{3},\s0\.8\)\\?"><td\sstyle="text-align:\sleft;"><a\shref=\\?"(.*?)\\?"\srel=\\?"noreferrer\\?">(.*?)<\/a>\s*<\/td>\s*(?:<\/td>\s*)?<td\salign=\\?"center\\?">.*?\sGMT<\/td><td\salign=\\?"center\\?">(.*?)<\/td><td\salign=\\?"center">(.*?)<\/td><\/tr>""", RegexOptions.IgnoreCase | RegexOptions.Compiled, "en-US")]
        private static partial Regex PackagedAppRegex { get; }

        [GeneratedRegex("""<a href="([\s\S]*?)" rel="noreferrer">([\s\S]*?)<\/a><\/td><td align="center">([\s\S]*?)<\/td><\/tr>""", RegexOptions.IgnoreCase | RegexOptions.Compiled, "en-US")]
        private static partial Regex NonPackagedAppRegex { get; }

        /// <summary>
        /// 初始化 HtmlParseService 类时添加 HtmlRequestHelper 生成的字符串数据
        /// </summary>
        internal static void InitializeParseData(HttpRequestData httpRequestData)
        {
            // 解析器在多次请求间复用。空响应也要覆盖上次内容，否则失败后会显示旧链接。
            parseContent = httpRequestData?.RequestContent ?? string.Empty;
        }

        /// <summary>
        /// 解析网页数据中包含的 CategoryID 信息
        /// </summary>
        internal static string HtmlParseCID()
        {
            if (string.IsNullOrEmpty(parseContent))
            {
                return string.Empty;
            }

            MatchCollection cidCollection = CIDRegex.Matches(parseContent);
            if (cidCollection.Count > 0)
            {
                GroupCollection cidGroups = cidCollection[0].Groups;

                if (cidGroups.Count > 1)
                {
                    return cidGroups[1].Value;
                }
            }
            return string.Empty;
        }

        /// <summary>
        /// 解析网页数据中包含的打包应用所有信息
        /// </summary>
        internal static ReadOnlyCollection<QueryLinksResultModel> HtmlParsePackagedAppLinkCollection(bool encryptedPackageFilter, bool blockMapFilter)
        {
            List<QueryLinksResultModel> queryLinksResultList = [];

            if (!string.IsNullOrEmpty(parseContent))
            {
                MatchCollection resultDataListCollection = PackagedAppRegex.Matches(parseContent);

                foreach (Match matchItem in resultDataListCollection)
                {
                    GroupCollection ResultDataListGroups = matchItem.Groups;

                    if (ResultDataListGroups.Count is 5)
                    {
                        QueryLinksResultModel queryLinksResult = new()
                        {
                            FileLink = ResultDataListGroups[1].Value,
                            FileName = ResultDataListGroups[2].Value,
                            FileSHA256 = ResultDataListGroups[3].Value,
                            FileSize = ResultDataListGroups[4].Value
                        };

                        queryLinksResultList.Add(queryLinksResult);
                    }
                }
            }

            // 按设置选项设置的内容过滤列表
            if (encryptedPackageFilter)
            {
                queryLinksResultList.RemoveAll(item =>
                    string.Equals(Path.GetExtension(item.FileName), ".eappx", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(Path.GetExtension(item.FileName), ".emsix", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(Path.GetExtension(item.FileName), ".eappxbundle", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(Path.GetExtension(item.FileName), ".emsixbundle", StringComparison.OrdinalIgnoreCase)
                );
            }

            if (blockMapFilter)
            {
                queryLinksResultList.RemoveAll(item => string.Equals(Path.GetExtension(item.FileName), ".blockmap", StringComparison.OrdinalIgnoreCase));
            }

            return queryLinksResultList.AsReadOnly();
        }

        /// <summary>
        /// 解析网页数据中包含的非打包应用所有信息
        /// </summary>
        internal static ReadOnlyCollection<QueryLinksResultModel> HtmlParseNonPackagedAppLinkCollection()
        {
            List<QueryLinksResultModel> queryLinksResultList = [];

            if (!string.IsNullOrEmpty(parseContent))
            {
                MatchCollection resultDataListCollection = NonPackagedAppRegex.Matches(parseContent);

                foreach (Match matchItem in resultDataListCollection)
                {
                    GroupCollection ResultDataListGroups = matchItem.Groups;

                    if (ResultDataListGroups.Count is 4)
                    {
                        QueryLinksResultModel queryLinksResult = new()
                        {
                            FileLink = ResultDataListGroups[1].Value,
                            FileName = ResultDataListGroups[2].Value,
                            FileSHA256 = ResultDataListGroups[3].Value,
                            FileSize = VolumeSizeHelper.ConvertVolumeSizeToString(0)
                        };

                        queryLinksResultList.Add(queryLinksResult);
                    }
                }
            }
            return queryLinksResultList.AsReadOnly();
        }
    }
}
