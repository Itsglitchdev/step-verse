using System;
using System.Threading.Tasks;

namespace StepVerse
{
    /// <summary>Reserves an available handle, retrying deterministic candidates.</summary>
    public static class HandleClaimService
    {
        public static async Task<string> Claim(IBackend backend, GuestIdentity guest, string name, int attempts)
        {
            foreach (string tag in TagGenerator.Candidates(guest.Key, TagGenerator.Normalize(name), attempts))
                if (await backend.ReserveHandle(TagGenerator.Normalize(name) + "_" + tag)) return tag;
            throw new InvalidOperationException("Name tags are busy. Please retry.");
        }
    }
}