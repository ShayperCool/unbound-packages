// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections;
using System.Collections.Generic;

namespace Unity.Services.Analytics
{
    public class CustomEvent : Event, IEnumerable
    {
        public CustomEvent(string name)
            : base(name)
        {
        }

        public object this[string key]
        {
            set => Add(key, value);
        }

        public void Add(string key, object value)
        {
            if (value == null)
            {
                throw new NullReferenceException("CustomEvent parameter value cannot be null.");
            }

            switch (value)
            {
                case string s:
                    SetParameter(key, s);
                    break;
                case bool b:
                    SetParameter(key, b);
                    break;
                case int i:
                    SetParameter(key, i);
                    break;
                case long l:
                    SetParameter(key, l);
                    break;
                case float f:
                    SetParameter(key, f);
                    break;
                case double d:
                    SetParameter(key, d);
                    break;
                default:
                    throw new ArgumentException(
                        $"Unsupported parameter value type '{value.GetType().FullName}' for key '{key}'. " +
                        "Supported types are string, bool, int, long, float, and double.",
                        nameof(value));
            }
        }

        public IEnumerator GetEnumerator()
        {
            foreach (KeyValuePair<string, ParameterValue> entry in Parameters)
            {
                yield return new KeyValuePair<string, object>(entry.Key, entry.Value.ToBoxedObject());
            }
        }
    }
}
