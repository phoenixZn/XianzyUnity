using System;
using System.Collections.Generic;
using System.Globalization;

namespace ActKit.Data
{
    /// <summary>
    /// 只读的字符串键值表，承载动画、帧、框上由使用方定制的扩展数据和帧事件参数。
    /// 底层只保证键唯一、保留声明顺序，不解释值的含义；数值按 InvariantCulture 解析。
    /// </summary>
    public sealed class PropertyBag
    {
        /// <summary>不含任何项的共享实例。实例不可变，可安全复用。</summary>
        public static readonly PropertyBag Empty = new PropertyBag(Array.Empty<string>(), Array.Empty<string>());

        // keys 与 values 按下标一一对应，保持数据中的声明顺序。项数通常很少，线性查找即可。
        private readonly string[] keys;
        private readonly string[] values;

        private PropertyBag(string[] keys, string[] values)
        {
            this.keys = keys;
            this.values = values;
        }

        /// <summary>从键值对构造。键为空或重复时抛出 <see cref="ArgumentException"/>，值为 null 时按空字符串保存。</summary>
        public PropertyBag(IEnumerable<KeyValuePair<string, string>> pairs)
        {
            if (pairs == null) throw new ArgumentNullException(nameof(pairs));
            var keyList = new List<string>();
            var valueList = new List<string>();
            foreach (var pair in pairs)
            {
                if (string.IsNullOrEmpty(pair.Key)) throw new ArgumentException("扩展数据的键不能为空");
                if (keyList.Contains(pair.Key)) throw new ArgumentException("扩展数据的键重复：" + pair.Key);
                keyList.Add(pair.Key);
                valueList.Add(pair.Value ?? string.Empty);
            }
            keys = keyList.ToArray();
            values = valueList.ToArray();
        }

        public int Count => keys.Length;

        public string KeyAt(int index) => keys[index];

        public string ValueAt(int index) => values[index];

        public bool Contains(string key) => IndexOf(key) >= 0;

        public bool TryGetString(string key, out string value)
        {
            int index = IndexOf(key);
            value = index >= 0 ? values[index] : null;
            return index >= 0;
        }

        /// <summary>键不存在或值不是整数时返回 false。</summary>
        public bool TryGetInt(string key, out int value)
        {
            value = 0;
            return TryGetString(key, out string text) &&
                int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }

        /// <summary>键不存在或值不是数字时返回 false。</summary>
        public bool TryGetFloat(string key, out float value)
        {
            value = 0f;
            return TryGetString(key, out string text) &&
                float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        /// <summary>接受 true/false（不区分大小写）与 1/0。键不存在或无法识别时返回 false。</summary>
        public bool TryGetBool(string key, out bool value)
        {
            value = false;
            if (!TryGetString(key, out string text)) return false;
            if (text == "1") { value = true; return true; }
            if (text == "0") return true;
            return bool.TryParse(text, out value);
        }

        public string GetString(string key, string fallback) => TryGetString(key, out string value) ? value : fallback;

        /// <summary>键不存在时返回 <paramref name="fallback"/>；键存在但无法解析时抛出 <see cref="FormatException"/>，避免数据错误被默认值掩盖。</summary>
        public int GetInt(string key, int fallback)
        {
            if (!Contains(key)) return fallback;
            if (TryGetInt(key, out int value)) return value;
            throw BadValue(key, "整数");
        }

        /// <inheritdoc cref="GetInt"/>
        public float GetFloat(string key, float fallback)
        {
            if (!Contains(key)) return fallback;
            if (TryGetFloat(key, out float value)) return value;
            throw BadValue(key, "数字");
        }

        /// <inheritdoc cref="GetInt"/>
        public bool GetBool(string key, bool fallback)
        {
            if (!Contains(key)) return fallback;
            if (TryGetBool(key, out bool value)) return value;
            throw BadValue(key, "布尔值");
        }

        private int IndexOf(string key)
        {
            for (int i = 0; i < keys.Length; i++)
                if (string.Equals(keys[i], key, StringComparison.Ordinal)) return i;
            return -1;
        }

        private FormatException BadValue(string key, string expected) =>
            new FormatException("扩展数据 " + key + " 的值 \"" + values[IndexOf(key)] + "\" 不是" + expected);
    }
}
