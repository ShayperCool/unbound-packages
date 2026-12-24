using System.Collections;
using System.Text.RegularExpressions;

namespace Unity.Collections.Tests
{
    public abstract class BurstCompatibilityTests
    {
        public static readonly Regex r = new Regex(@"^.*$", RegexOptions.Compiled);

        protected BurstCompatibilityTests(
            string assemblyNameToVerifyBurstCompatibility,
            string generatedCodePath,
            string generatedCodeAssemblyName,
            string testScenePath)
        {
        }

        protected BurstCompatibilityTests(
            string[] assemblyNamesToVerifyBurstCompatibility,
            string generatedCodePath,
            string generatedCodeAssemblyName,
            string testScenePath)
        {
        }

        public IEnumerator CompatibilityTests()
        {
            yield break;
        }
    }
}
