using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;

namespace Providers.Utility
{
    public static class Utility
    {
        public static T GetFindFirstOrDefault<T>(this IEnumerable<T> collection, Func<T, bool> condition)
        {
            foreach (T item in collection)
            {
                if (condition(item))
                {
                    return item;
                }
            }

            return default(T);
        }

        public static bool FileExists(string fileUrl)
        {
            bool fileExist = false;
            using (HttpClient client = new HttpClient())
            {
                try
                {
                    HttpResponseMessage response = client.SendAsync(new HttpRequestMessage(HttpMethod.Head, fileUrl.Replace('\\', '/'))).Result;
                    if (response.StatusCode == HttpStatusCode.OK)
                    {
                        fileExist = true;
                    }
                }
                catch (HttpRequestException)
                {
                    // Handle exceptions (e.g., network error, server unreachable)
                    fileExist = false;
                }
                catch (Exception ex)
                {
                    // Handle exceptions (e.g., network error, server unreachable)
                    fileExist = false;
                }
            }

            return fileExist;
        }

        public static string GenerateMD5Hash(this string input)
        {
            using (MD5 md5 = MD5.Create())
            {
                byte[] inputBytes = System.Text.Encoding.ASCII.GetBytes(input);
                byte[] hashBytes = md5.ComputeHash(inputBytes);

                return Convert.ToHexString(hashBytes); 
            }
        }

        public static string GenerateSHA256Hash(this string input)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] inputBytes = Encoding.UTF8.GetBytes(input);
                byte[] hashBytes = sha256.ComputeHash(inputBytes);

                StringBuilder builder = new StringBuilder();

                for (int i = 0; i < hashBytes.Length; i++)
                {
                    builder.Append(hashBytes[i].ToString("x2"));
                }

                return builder.ToString();
            }
        }
        public static DataTable ConverttoDatatable(List<dynamic> dynData)
        {
            DataTable dt = new DataTable();

            if (dynData.Count > 0)
            {
                for (int j = 0; j < dynData.Count; j++)
                {
                    var properties = ((IDictionary<string, object>)dynData[j]).Keys.ToList();
                    var values = ((IDictionary<string, object>)dynData[j]).Values.ToList();

                    dt.Rows.Add();
                    for (int i = 0; i < properties.Count; i++)
                    {
                        if (!dt.Columns.Contains(properties[i]))
                        {
                            dt.Columns.Add(properties[i].ToString());
                        }
                        else if (dt.Columns.Contains(properties[i]) && j == 0)
                        {
                            dt.Columns.Add(properties[i].ToString() + i.ToString());
                        }
                        dt.Rows[j][i] = values[i];
                    }
                }
            }

            return dt;
        }
    }
}
