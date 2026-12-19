using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace StepVerse
{
    public sealed class SquadService
    {
        public const int Capacity = 4;
        private readonly IBackend backend;
        private static readonly Random Random = new();
        private static readonly string[] Slots = { "a", "b", "c", "d" };

        public SquadService(IBackend backend) => this.backend = backend;

        public async Task<string> Create(string handle, string day, int steps)
        {
            for (int attempt = 0; attempt < 8; attempt++)
            {
                string code = new string(Enumerable.Range(0, 4).Select(_ => (char)('A' + Random.Next(26))).ToArray());
                if ((await backend.Read($"squads/{code}")).Exists)
                    continue;

                await backend.Update(new Dictionary<string, object>
                {
                    [$"squads/{code}/info"] = SocialData.Fields(("name", handle + "'s squad"),
                        ("ownerUid", backend.Uid), ("createdAt", SocialData.Now)),
                    [$"squads/{code}/members/{backend.Uid}"] = true,
                    [$"squads/{code}/slots/a"] = backend.Uid,
                    [$"users/{backend.Uid}/squadId"] = code,
                    [$"squadDaily/{day}/{code}/{backend.Uid}"] = steps
                });
                return code;
            }
            throw new InvalidOperationException("Could not generate a squad code. Try again.");
        }

        public async Task<string> Join(string code, string day, int steps)
        {
            code = code.Trim().ToUpperInvariant();
            if (code.Length != 4 || code.Any(c => c < 'A' || c > 'Z'))
                throw new InvalidOperationException("Enter a four-letter squad code.");
            var squad = await backend.Read($"squads/{code}");
            if (!squad["info"].Exists)
                throw new InvalidOperationException("Squad not found.");
            if (squad["members"][backend.Uid].True)
                return code;
            string slot = Slots.FirstOrDefault(s => !squad["slots"][s].Exists);
            if (slot == null || squad["members"].Children.Count() >= Capacity)
                throw new InvalidOperationException("Squad is full.");

            await backend.Update(new Dictionary<string, object>
            {
                [$"squads/{code}/members/{backend.Uid}"] = true,
                [$"squads/{code}/slots/{slot}"] = backend.Uid,
                [$"users/{backend.Uid}/squadId"] = code,
                [$"squadDaily/{day}/{code}/{backend.Uid}"] = steps
            });
            return code;
        }

        public async Task Leave(string code, string day)
        {
            var slots = await backend.Read($"squads/{code}/slots");
            var changes = new Dictionary<string, object>
            {
                [$"squads/{code}/members/{backend.Uid}"] = null,
                [$"users/{backend.Uid}/squadId"] = null,
                [$"squadDaily/{day}/{code}/{backend.Uid}"] = null
            };
            foreach (var slot in slots.Children)
                if (new DataNode(slot.Value).Text == backend.Uid)
                    changes[$"squads/{code}/slots/{slot.Key}"] = null;
            await backend.Update(changes);
        }

        public static bool GoalReached(int memberCount, long total, int stepsPerMember) =>
            memberCount > 0 && total >= (long)memberCount * stepsPerMember;
    }
}
