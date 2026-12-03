using System;
using System.Globalization;
using EgorLin.UIWidgets.Core;
using EgorLin.UIWidgets.Core.Attributes;
using TMPro;
using UnityEngine;

namespace EgorLin.UIWidgets.Components
{
    public sealed class TextWidget : UIWidget
    {
        [SerializeField, RequiredReference] private TMP_Text _text;

        private bool _hasCachedText;
        private string _lastText;
        private bool _hasCachedLong;
        private long _lastLong;
        private bool _hasCachedDouble;
        private double _lastDouble;
        private string _lastFormat;
        private string _compositeFormat;
        private char[] _charBuffer;

        public TMP_Text Text => _text != null ? _text : (_text = GetComponentInChildren<TMP_Text>(true));

        public Color Color
        {
            get => Text != null ? Text.color : default;
            set
            {
                if (Text != null)
                {
                    Text.color = value;
                }
            }
        }

        public void SetText(string value)
        {
            value ??= string.Empty;

            if (_hasCachedText && string.Equals(_lastText, value, StringComparison.Ordinal))
            {
                return;
            }

            _hasCachedText = true;
            _lastText = value;
            _hasCachedLong = false;
            _hasCachedDouble = false;

            var tmp = Text;
            if (tmp != null)
            {
                tmp.SetText(value);
            }

            NotifyTextChanged(value);
        }

        public void SetText(ReadOnlySpan<char> chars)
        {
            _hasCachedText = false;
            _hasCachedLong = false;
            _hasCachedDouble = false;

            var tmp = Text;
            if (tmp == null)
            {
                return;
            }

            EnsureBuffer(chars.Length);
            chars.CopyTo(_charBuffer);
            tmp.SetCharArray(_charBuffer, 0, chars.Length);
        }

        public void SetTextFormat<T0>(string format, T0 arg0)
        {
            SetText(string.Format(CultureInfo.InvariantCulture, format, arg0));
        }

        public void SetTextFormat<T0, T1>(string format, T0 arg0, T1 arg1)
        {
            SetText(string.Format(CultureInfo.InvariantCulture, format, arg0, arg1));
        }

        public void SetValueFormat(string compositeFormat)
        {
            if (string.Equals(_compositeFormat, compositeFormat, StringComparison.Ordinal))
            {
                return;
            }

            _compositeFormat = compositeFormat;
            if (_hasCachedLong)
            {
                RenderLong(_lastLong, _lastFormat);
            }
            else if (_hasCachedDouble)
            {
                RenderDouble(_lastDouble, _lastFormat);
            }
        }

        public void SetValue(long value, string format = null)
        {
            if (_hasCachedLong && _lastLong == value && string.Equals(_lastFormat, format, StringComparison.Ordinal))
            {
                return;
            }

            _hasCachedLong = true;
            _lastLong = value;
            _lastFormat = format;
            _hasCachedText = false;
            _hasCachedDouble = false;

            RenderLong(value, format);
            NotifyValueChanged(value);
        }

        public void SetValue(double value, string format = null)
        {
            if (_hasCachedDouble && _lastDouble == value && string.Equals(_lastFormat, format, StringComparison.Ordinal))
            {
                return;
            }

            _hasCachedDouble = true;
            _lastDouble = value;
            _lastFormat = format;
            _hasCachedText = false;
            _hasCachedLong = false;

            RenderDouble(value, format);
            NotifyValueChanged(value);
        }

        private void RenderLong(long value, string format)
        {
            var tmp = Text;
            if (tmp == null)
            {
                return;
            }

            if (!string.IsNullOrEmpty(_compositeFormat))
            {
                var numStr = format != null ? value.ToString(format, CultureInfo.InvariantCulture) : value.ToString(CultureInfo.InvariantCulture);
                tmp.SetText(string.Format(CultureInfo.InvariantCulture, _compositeFormat, numStr));
                return;
            }

            EnsureBuffer(64);
            if (value.TryFormat(_charBuffer, out var written, format, CultureInfo.InvariantCulture))
            {
                tmp.SetCharArray(_charBuffer, 0, written);
            }
            else
            {
                tmp.SetText(value.ToString(format, CultureInfo.InvariantCulture));
            }
        }

        private void RenderDouble(double value, string format)
        {
            var tmp = Text;
            if (tmp == null)
            {
                return;
            }

            if (!string.IsNullOrEmpty(_compositeFormat))
            {
                var numStr = format != null ? value.ToString(format, CultureInfo.InvariantCulture) : value.ToString(CultureInfo.InvariantCulture);
                tmp.SetText(string.Format(CultureInfo.InvariantCulture, _compositeFormat, numStr));
                return;
            }

            EnsureBuffer(64);
            if (value.TryFormat(_charBuffer, out var written, format, CultureInfo.InvariantCulture))
            {
                tmp.SetCharArray(_charBuffer, 0, written);
            }
            else
            {
                tmp.SetText(value.ToString(format, CultureInfo.InvariantCulture));
            }
        }

        public void SetColor(Color color)
        {
            Color = color;
        }

        protected override void OnPoolReturn()
        {
            base.OnPoolReturn();
            _hasCachedText = false;
            _hasCachedLong = false;
            _hasCachedDouble = false;
            _lastText = null;
            _lastFormat = null;
            _compositeFormat = null;
        }

        private void EnsureBuffer(int requiredSize)
        {
            if (_charBuffer == null || _charBuffer.Length < requiredSize)
            {
                _charBuffer = new char[Math.Max(requiredSize, 64)];
            }
        }

        private void NotifyTextChanged(string value)
        {
            var modules = Modules;
            for (var i = 0; i < modules.Count; i++)
            {
                if (modules[i] is ITextModule textModule)
                {
                    textModule.OnTextChanged(value);
                }
            }
        }

        private void NotifyValueChanged(double value)
        {
            var modules = Modules;
            for (var i = 0; i < modules.Count; i++)
            {
                if (modules[i] is ITextModule textModule)
                {
                    textModule.OnValueChanged(value);
                }
            }
        }
    }
}
