#if STEPVERSE_LEGACY_HANDLE_LOGIN
using System;

namespace StepVerse
{
    internal static class LegacyHandleLogin
    {
        public static (string Email, string Password) Credentials(string handle)
        {
            string canonical = handle.ToLowerInvariant();
            return (canonical + "@stepverse.demo", "StepVerse-Demo-" + canonical + "-01");
        }
    }
}
#endif