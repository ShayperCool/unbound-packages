// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml;
using NUnit.Framework.Interfaces;

namespace UnityEditor.TestTools.TestRunner.Api
{
    internal class ResultsWriter
    {
        public ResultsWriter()
        {
        }

        public void WriteResultToFile(ITestResultAdaptor result, string filePath)
        {
            if (result == null)
                throw new ArgumentNullException(nameof(result));
            if (string.IsNullOrEmpty(filePath))
                throw new ArgumentException("Result XML path must not be null or empty.", nameof(filePath));

            string dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var settings = new XmlWriterSettings
            {
                Indent = true,
                Encoding = new UTF8Encoding(false),
                NewLineChars = "\n"
            };

            using (var streamWriter = new StreamWriter(filePath, false, new UTF8Encoding(false)))
            {
                WriteResultToStream(result, streamWriter, settings);
            }
        }

        public void WriteResultToStream(ITestResultAdaptor result, StreamWriter streamWriter, XmlWriterSettings settings = null)
        {
            if (result == null)
                throw new ArgumentNullException(nameof(result));
            if (streamWriter == null)
                throw new ArgumentNullException(nameof(streamWriter));

            var writerSettings = settings ?? new XmlWriterSettings
            {
                Indent = true,
                Encoding = new UTF8Encoding(false),
                NewLineChars = "\n"
            };

            var testRunNode = BuildTestRunNode(result);
            using (var xmlWriter = XmlWriter.Create(streamWriter, writerSettings))
            {
                testRunNode.WriteTo(xmlWriter);
                xmlWriter.Flush();
            }
        }

        private static TNode BuildTestRunNode(ITestResultAdaptor result)
        {
            var root = new TNode("test-run");
            int total = result.PassCount + result.FailCount + result.SkipCount + result.InconclusiveCount;
            int testCaseCount = result.Test != null ? result.Test.TestCaseCount : total;

            root.AddAttribute("id", "2");
            root.AddAttribute("testcasecount", testCaseCount.ToString(CultureInfo.InvariantCulture));
            root.AddAttribute("result", result.TestStatus.ToString());
            root.AddAttribute("total", total.ToString(CultureInfo.InvariantCulture));
            root.AddAttribute("passed", result.PassCount.ToString(CultureInfo.InvariantCulture));
            root.AddAttribute("failed", result.FailCount.ToString(CultureInfo.InvariantCulture));
            root.AddAttribute("inconclusive", result.InconclusiveCount.ToString(CultureInfo.InvariantCulture));
            root.AddAttribute("skipped", result.SkipCount.ToString(CultureInfo.InvariantCulture));
            root.AddAttribute("asserts", result.AssertCount.ToString(CultureInfo.InvariantCulture));
            root.AddAttribute("engine-version", "3.5.0.0");
            root.AddAttribute("clr-version", Environment.Version.ToString());
            root.AddAttribute("start-time", result.StartTime.ToUniversalTime().ToString("yyyy-MM-dd HH:mm:ssZ", CultureInfo.InvariantCulture));
            root.AddAttribute("end-time", result.EndTime.ToUniversalTime().ToString("yyyy-MM-dd HH:mm:ssZ", CultureInfo.InvariantCulture));
            root.AddAttribute("duration", result.Duration.ToString("0.0000000", CultureInfo.InvariantCulture));

            var innerXml = result.ToXml();
            if (innerXml != null)
            {
                root.ChildNodes.Add(innerXml);
            }

            return root;
        }
    }
}
