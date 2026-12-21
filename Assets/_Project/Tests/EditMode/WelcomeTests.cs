using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;

namespace StepVerse.Tests
{
    public sealed class WelcomeTests
    {
        [TestCase(" ab ",false)]
        [TestCase(" Saurav ",true)]
        [TestCase("A B_12",true)]
        [TestCase("A  B",false)]
        [TestCase("A-B",false)]
        [TestCase("abcdefghijklmn",false)]
        [TestCase("fuck",false)]
        public void ValidatesNames(string name,bool expected) =>
            Assert.That(NameValidator.Validate(name,3,12,new[]{"fuck"}).Valid,Is.EqualTo(expected));

        [Test]
        public void TagsAndFormattingAreStable()
        {
            var tags=TagGenerator.Candidates("key","saurav",12).ToArray();
            Assert.That(tags,Is.EqualTo(TagGenerator.Candidates("key","saurav",12).ToArray()));
            Assert.That(tags,Is.Not.EqualTo(TagGenerator.Candidates("different","saurav",12).ToArray()));
            Assert.That(tags.Distinct().Count(),Is.EqualTo(12));
            Assert.That(tags.All(tag=>tag.Length==3&&tag.All(c=>TagGenerator.Alphabet.Contains(c))),Is.True);
            Assert.That(HandleFormatter.Plain("Saurav",tags[0]),Does.StartWith("Saurav#"));
            Assert.That(HandleFormatter.Rich("Saurav#ABC"),Does.Contain("<color="));
        }

        [Test]
        public async Task HandleCollisionTriesNextCandidate()
        {
            var guest=GuestIdentity.Create();
            var database = new MockDatabase();
            var backend = new MockBackend(database);
            await backend.SignInGuest(guest);
            var other = new MockBackend(database);
            await other.SignInGuest(GuestIdentity.Create());
            var tags = TagGenerator.Candidates(guest.Key, "test", 12).ToArray();
            Assert.That(await other.ReserveHandle("test_" + tags[0]), Is.True);
            Assert.That(await HandleClaimService.Claim(backend, guest, "Test", 12), Is.EqualTo(tags[1]));
            var all = new MockBackend(new MockDatabase());
            await all.SignInGuest(guest);
            Assert.That(await HandleClaimService.Claim(all, guest, "Test", 12), Is.EqualTo(tags[0]));
            var full = new MockDatabase();
            var claimant = new MockBackend(full);
            await claimant.SignInGuest(guest);
            var owner = new MockBackend(full);
            await owner.SignInGuest(GuestIdentity.Create());
            foreach (string tag in tags) await owner.ReserveHandle("test_" + tag);
            Assert.ThrowsAsync<System.InvalidOperationException>(async () => await HandleClaimService.Claim(claimant, guest, "Test", 12));
        }

        [Test]
        public void GuestsArePersistedAndScoped()
        {
            string old=GuestStore.OverrideProfile;
            try
            {
                GuestStore.OverrideProfile="WelcomeQA_A";
                PlayerPrefs.DeleteKey(GuestStore.Scoped("StepVerse.Guest"));
                PlayerPrefs.SetString(GuestStore.Scoped(GameServices.HandleKey),"Old Handle");
                var a=GuestStore.LoadOrCreate();
                Assert.That(a.Key.Length,Is.EqualTo(32));
                Assert.That(a.Secret.Length,Is.EqualTo(32));
                Assert.That(a.LegacyName,Is.EqualTo("Old Handle"));
                Assert.That(GuestStore.LoadOrCreate().Key,Is.EqualTo(a.Key));
                GuestStore.OverrideProfile="WelcomeQA_B";
                PlayerPrefs.DeleteKey(GuestStore.Scoped("StepVerse.Guest"));
                var b=GuestStore.LoadOrCreate();
                Assert.That(b.Key,Is.Not.EqualTo(a.Key));
            }
            finally { GuestStore.OverrideProfile=old; }
        }

        [Test]
        public async Task GuestProfilesUseDistinctMockUids()
        {
            var a = new MockBackend();
            var b = new MockBackend();
            await a.SignInGuest(GuestIdentity.Create());
            await b.SignInGuest(GuestIdentity.Create());
            Assert.That(a.Uid, Is.Not.EqualTo(b.Uid));
            Debug.Log($"STEPVERSE_WELCOME distinct guest uids A={a.Uid} B={b.Uid}");
        }

        [Test]
        public void ReturningFlowCanProceedOffline()
        {
            var flow=new WelcomeFlow(true);
            Assert.That(flow.State,Is.EqualTo(WelcomeFlow.Phase.ReturningAutoLogin));
            flow.SignIn(); flow.Claim(); flow.Complete();
            Assert.That(flow.State,Is.EqualTo(WelcomeFlow.Phase.Done));
            Assert.That(WelcomeFlow.CanContinueOffline(true,true,false),Is.True);
            Assert.That(WelcomeFlow.CanContinueOffline(false,true,true),Is.False);
        }
    }
}