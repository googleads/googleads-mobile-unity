using System.Collections.Generic;

namespace GoogleMobileAds.Common
{
    internal static class TestLaunchOptions
    {
        private static readonly Dictionary<string, string> _requestExtras =
            new Dictionary<string, string>();

        internal static Dictionary<string, string> RequestExtras
        {
            get
            {
                return _requestExtras;
            }
        }
    }
}
