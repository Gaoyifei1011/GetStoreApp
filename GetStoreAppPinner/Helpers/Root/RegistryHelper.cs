using GetStoreAppPinner.Services.Root;
using GetStoreAppPinner.WindowsAPI.PInvoke.Advapi32;
using System;
using System.Text;
using Windows.Foundation.Diagnostics;

// 抑制 CA1806 警告
#pragma warning disable CA1806

namespace GetStoreApp.Helpers.Root
{
    /// <summary>
    /// 注册表读取辅助类
    /// </summary>
    internal static class RegistryHelper
    {
        /// <summary>
        /// 读取注册表指定项的内容
        /// </summary>
        internal static T ReadRegistryKey<T>(nuint rootRegistryKey, string rootKey, string key)
        {
            T value = default;
            try
            {
                if ((Equals(rootRegistryKey, ReservedKeyHandles.HKEY_CLASSES_ROOT) || Equals(rootRegistryKey, ReservedKeyHandles.HKEY_CURRENT_CONFIG) || Equals(rootRegistryKey, ReservedKeyHandles.HKEY_CURRENT_USER) || Equals(rootRegistryKey, ReservedKeyHandles.HKEY_LOCAL_MACHINE) || Equals(rootRegistryKey, ReservedKeyHandles.HKEY_PERFORMANCE_DATA) || Equals(rootRegistryKey, ReservedKeyHandles.HKEY_USERS)) && Advapi32Library.RegOpenKeyEx(rootRegistryKey, rootKey, 0, REGSAM.KEY_READ, out nint hKey) is 0)
                {
                    try
                    {
                        int size = 0;
                        object getValue = null;

                        if (Advapi32Library.RegQueryValueEx(hKey, key, nint.Zero, out REG_VALUE_TYPE type, null, ref size) is 0 && size is not 0)
                        {
                            byte[] data = new byte[size];
                            if (Advapi32Library.RegQueryValueEx(hKey, key, nint.Zero, out type, data, ref size) is 0)
                            {
                                if (type is REG_VALUE_TYPE.REG_SZ || type is REG_VALUE_TYPE.REG_EXPAND_SZ)
                                {
                                    getValue = Encoding.Unicode.GetString(data).TrimEnd('\0');
                                }
                                else if (type is REG_VALUE_TYPE.REG_BINARY)
                                {
                                    getValue = data;
                                }
                                else if (type is REG_VALUE_TYPE.REG_DWORD || type is REG_VALUE_TYPE.REG_DWORD_LITTLE_ENDIAN)
                                {
                                    getValue = BitConverter.ToInt32(data, 0);
                                }
                                else if (type is REG_VALUE_TYPE.REG_DWORD_BIG_ENDIAN)
                                {
                                    if (data.Length >= 4)
                                    {
                                        byte[] reversed = [data[3], data[2], data[1], data[0]];
                                        getValue = BitConverter.ToInt32(reversed, 0);
                                    }
                                }
                                else if (type is REG_VALUE_TYPE.REG_LINK)
                                {
                                    getValue = Encoding.Unicode.GetString(data).TrimEnd('\0');
                                }
                                else if (type is REG_VALUE_TYPE.REG_MULTI_SZ)
                                {
                                    string valueResult = Encoding.Unicode.GetString(data).TrimEnd('\0');
                                    getValue = valueResult.Split(['\0'], StringSplitOptions.RemoveEmptyEntries);
                                }
                                else if (type is REG_VALUE_TYPE.REG_QWORD || type is REG_VALUE_TYPE.REG_QWORD_LITTLE_ENDIAN)
                                {
                                    getValue = BitConverter.ToInt64(data, 0);
                                }
                            }
                        }

                        if (getValue is not null)
                        {
                            if (Equals(typeof(T), typeof(bool)) || Equals(typeof(T), typeof(bool?)))
                            {
                                value = (T)(object)Convert.ToBoolean(getValue);
                            }
                            else if (Equals(typeof(T), typeof(int)) || Equals(typeof(T), typeof(int?)))
                            {
                                value = (T)(object)Convert.ToInt32(getValue);
                            }
                            else if (Equals(typeof(T), typeof(uint)) || Equals(typeof(T), typeof(uint?)))
                            {
                                // DWORD 的最高位可能为 1。按原始位模式转为 uint，避免将有符号负数
                                // 交给 Convert.ToUInt32 时溢出。其他来源的值仍按常规方式转换。
                                value = (T)(object)(getValue is int signed ? unchecked((uint)signed) : Convert.ToUInt32(getValue));
                            }
                            else if (Equals(typeof(T), typeof(long)) || Equals(typeof(T), typeof(long?)))
                            {
                                value = (T)(object)Convert.ToInt64(getValue);
                            }
                            else if (Equals(typeof(T), typeof(ulong)) || Equals(typeof(T), typeof(ulong?)))
                            {
                                // QWORD 同样保留全部 64 位，尤其是最高位为 1 的标志值。
                                value = (T)(object)(getValue is long signed ? unchecked((ulong)signed) : Convert.ToUInt64(getValue));
                            }
                            else if (Equals(typeof(T), typeof(string)))
                            {
                                value = (T)(object)Convert.ToString(getValue);
                            }
                            else
                            {
                                value = (T)getValue;
                            }
                        }
                    }
                    finally
                    {
                        // 句柄属于本次打开操作。即使第二次读取失败，或上面的类型转换抛出异常，
                        // 也必须在 finally 中关闭它。
                        Advapi32Library.RegCloseKey(hKey);
                    }
                }
            }
            catch (Exception e)
            {
                LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreAppPinner), nameof(RegistryHelper), nameof(ReadRegistryKey), 1, e);
            }

            return value;
        }
    }
}
