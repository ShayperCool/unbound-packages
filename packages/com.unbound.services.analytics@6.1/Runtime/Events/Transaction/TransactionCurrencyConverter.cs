// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Unity.Services.Analytics
{
    internal static class TransactionCurrencyConverter
    {
        private static readonly Dictionary<string, double> s_CurrencyScales = BuildCurrencyScaleTable();

        private static Dictionary<string, double> BuildCurrencyScaleTable()
        {
            var table = new Dictionary<string, double>(168, StringComparer.OrdinalIgnoreCase);

            // 0 decimal places (scale = 1)
            string[] zeroDecimals =
            {
                "BIF", "CLP", "DJF", "GNF", "ISK", "JPY", "KMF", "KRW", "PYG",
                "RWF", "UGX", "UYI", "VND", "VUV", "XAF", "XOF", "XPF",
            };
            for (int i = 0; i < zeroDecimals.Length; i++)
            {
                table[zeroDecimals[i]] = 1.0;
            }

            // 2 decimal places (scale = 100)
            string[] twoDecimals =
            {
                "AED", "AFN", "ALL", "AMD", "ANG", "AOA", "ARS", "AUD", "AWG", "AZN",
                "BAM", "BBD", "BDT", "BGN", "BMD", "BND", "BOB", "BOV", "BRL", "BSD",
                "BTN", "BWP", "BYN", "BZD", "CAD", "CDF", "CHE", "CHF", "CHW", "CNY",
                "COP", "COU", "CRC", "CUC", "CUP", "CVE", "CZK", "DKK", "DOP", "DZD",
                "EGP", "ERN", "ETB", "EUR", "FJD", "FKP", "GBP", "GEL", "GHS", "GIP",
                "GMD", "GTQ", "GYD", "HKD", "HNL", "HRK", "HTG", "HUF", "IDR", "ILS",
                "INR", "IRR", "JMD", "KES", "KGS", "KHR", "KPW", "KYD", "KZT", "LAK",
                "LBP", "LKR", "LRD", "LSL", "MAD", "MDL", "MGA", "MKD", "MMK", "MNT",
                "MOP", "MRU", "MUR", "MVR", "MWK", "MXN", "MXV", "MYR", "MZN", "NAD",
                "NGN", "NIO", "NOK", "NPR", "NZD", "PAB", "PEN", "PGK", "PHP", "PKR",
                "PLN", "QAR", "RON", "RSD", "RUB", "SAR", "SBD", "SCR", "SDG", "SEK",
                "SGD", "SHP", "SLL", "SOS", "SRD", "SSP", "STN", "SVC", "SYP", "SZL",
                "THB", "TJS", "TMT", "TOP", "TRY", "TTD", "TWD", "TZS", "UAH", "USD",
                "USN", "UYU", "UZS", "VED", "VES", "WST", "XCD", "YER", "ZAR", "ZMW",
                "ZWL",
            };
            for (int i = 0; i < twoDecimals.Length; i++)
            {
                table[twoDecimals[i]] = 100.0;
            }

            // 3 decimal places (scale = 1000)
            string[] threeDecimals =
            {
                "BHD", "IQD", "JOD", "KWD", "LYD", "OMR", "TND",
            };
            for (int i = 0; i < threeDecimals.Length; i++)
            {
                table[threeDecimals[i]] = 1000.0;
            }

            // 4 decimal places (scale = 10000)
            table["CLF"] = 10000.0;
            table["UYW"] = 10000.0;

            return table;
        }

        public static long Convert(string currencyCode, double value)
        {
            if (string.IsNullOrEmpty(currencyCode))
            {
                throw new ArgumentNullException(nameof(currencyCode));
            }

            if (s_CurrencyScales.TryGetValue(currencyCode, out double scale))
            {
                return (long)(value * scale);
            }

            Debug.LogWarning($"Currency code '{currencyCode}' is not a recognized ISO 4217 currency with minor units.");
            return 0L;
        }
    }
}
