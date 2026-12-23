using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace SilverSwitch.Core
{
    public static class JsonUtil
    {
        public static JavaScriptSerializer CreateSerializer()
        {
            return new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        }

        public static T Deserialize<T>(string json)
        {
            return CreateSerializer().Deserialize<T>(json);
        }

        public static object DeserializeObject(string json)
        {
            return CreateSerializer().DeserializeObject(json);
        }

        public static string Serialize(object value)
        {
            return CreateSerializer().Serialize(value);
        }

        public static string ReadJsonLine(string path)
        {
            string text = File.ReadAllText(path, Encoding.UTF8);
            if (text.Length > 0 && text[0] == '\uFEFF')
                text = text.Substring(1);
            int newline = text.IndexOf('\n');
            if (newline >= 0)
                text = text.Substring(0, newline);
            return text.Trim();
        }

        public static object ReadJsonLineObject(string path)
        {
            return DeserializeObject(ReadJsonLine(path));
        }

        public static Dictionary<string, object> FindObject(object root, string key)
        {
            if (root == null)
                return null;
            object[] arr = root as object[];
            if (arr != null)
            {
                foreach (object item in arr)
                {
                    Dictionary<string, object> d = item as Dictionary<string, object>;
                    if (d != null && d.ContainsKey(key))
                        return d;
                }
                return null;
            }
            Dictionary<string, object> single = root as Dictionary<string, object>;
            if (single != null && single.ContainsKey(key))
                return single;
            return null;
        }

        public static string GetString(Dictionary<string, object> dict, string key)
        {
            if (dict == null || !dict.ContainsKey(key) || dict[key] == null)
                return null;
            object value = dict[key];
            return value as string ?? Convert.ToString(value);
        }

        public static string Sha256Hex(string text)
        {
            using (System.Security.Cryptography.SHA256 sha = System.Security.Cryptography.SHA256.Create())
            {
                byte[] bytes = Encoding.UTF8.GetBytes(text);
                byte[] hash = sha.ComputeHash(bytes);
                StringBuilder sb = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash)
                    sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }
    }
}
