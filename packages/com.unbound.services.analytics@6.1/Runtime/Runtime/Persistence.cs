// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using UnityEngine;

namespace Unity.Services.Analytics.Internal
{
    internal sealed class PlayerPrefsPersistence
    {
        public string GetString(string key, string defaultValue = null)
        {
            try
            {
                return PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key, defaultValue) : defaultValue;
            }
            catch (Exception)
            {
                return defaultValue;
            }
        }

        public void SetString(string key, string value)
        {
            try
            {
                PlayerPrefs.SetString(key, value ?? string.Empty);
            }
            catch (Exception)
            {
                // Ignore persistence errors in restricted test or sandbox environments.
            }
        }

        public int GetInt(string key, int defaultValue = 0)
        {
            try
            {
                return PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key, defaultValue) : defaultValue;
            }
            catch (Exception)
            {
                return defaultValue;
            }
        }

        public void SetInt(string key, int value)
        {
            try
            {
                PlayerPrefs.SetInt(key, value);
            }
            catch (Exception)
            {
                // Ignore persistence errors in restricted test or sandbox environments.
            }
        }

        public void DeleteKey(string key)
        {
            try
            {
                PlayerPrefs.DeleteKey(key);
            }
            catch (Exception)
            {
                // Ignore persistence errors in restricted test or sandbox environments.
            }
        }

        public void Save()
        {
            try
            {
                PlayerPrefs.Save();
            }
            catch (Exception)
            {
                // Ignore persistence errors in restricted test or sandbox environments.
            }
        }
    }
}
