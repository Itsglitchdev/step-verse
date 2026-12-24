namespace StepVerse
{
    internal static class JourneyStories
    {
        public static readonly string[][] Stories = {
            new[] { "The Corner Store", "Sometimes being noticed is enough.", "The last train leaves you near a tiny glowing shop.", "A cashier named Nia waves you inside.", "You shake the rain from your jacket. Nia hands you a towel.", "The shop's radio plays a song you recognize.", "Nia asks why you are still out this late.", "{subject} {verb:tell} her about a day that felt too quiet.", "She admits the shop can feel lonely, too.", "You help her stack a few misplaced postcards.", "She shows you a postcard of a rooftop nearby.", "Before you go, she writes a message on its back.", "It says: You don't have to have everything figured out." },
            new[] { "A Seat on the Roof", "Small invitations can become real friendships.", "The postcard leads you to a quiet rooftop.", "A stranger, Ren, is trying to unfold a stubborn chair.", "You offer a hand and the chair finally clicks open.", "Ren has brought two cups of tea by mistake.", "You sit together, watching the lights below.", "{subject} {verb:notice} Ren keeps checking an empty message thread.", "You stay on the roof while the lights come on below.", "Ren brings out two paper stars they folded on the train.", "You both leave a little paper star on the railing.", "Ren says the second chair will be here tomorrow.", "The city feels a little less enormous." },
            new[] { "The Unsent Message", "Honesty can sound quieter than perfection.", "At the station a message sits unfinished on your phone.", "Nia asks what you keep rewriting.", "You admit you want to reconnect with someone.", "The words never seem quite good enough.", "Nia brings a fresh towel and leaves you to think.", "{subject} {verb:write} a short hello instead of a perfect speech.", "You put the phone away while waiting for a reply.", "A bus passes and splashes water across the curb.", "You read the reply again when the bus stops.", "You smile at a screen that once made you nervous.", "One small message made room for another." },
            new[] { "The Empty Platform", "Rest is part of moving forward.", "The station is almost empty tonight.", "A transit worker named Sol is sweeping the platform.", "You ask whether the next train is late.", "Sol says the timetable has changed.", "Waiting feels frustrating, even when there is nothing to fix.", "{subject} {verb:sit} beside a tired traveler.", "Sol shares a thermos and a story about missing a train.", "You watch rain fall without checking the time.", "The quiet gives your thoughts space to settle.", "A distant train light finally appears.", "You board with a slower, lighter breath." },
            new[] { "Paper Lanterns", "Sharing a little doesn't leave you with less.", "A lantern stall glows on a side street.", "Ren is helping the owner tie ribbons.", "A lantern with a torn corner casts a star on the table.", "You hold it steady while Ren repairs it.", "The owner offers each of you a spare lantern.", "You look down and see spare ribbon beneath the table.", "The child lights up with a huge smile.", "You walk together under the string of lights.", "Ren ties a leftover ribbon to your bag as a tiny souvenir.", "The street seems warmer than when you arrived.", "Kindness has a way of traveling." },
            new[] { "The Wrong Turn", "Getting lost can change what you discover.", "You take a shortcut down an unfamiliar alley.", "A little bookshop occupies an old tram shelter.", "The keeper, Imani, is sorting donated books.", "You ask for directions and she offers you a map.", "One book falls open to a handwritten note.", "{subject} {verb:read} a sentence about beginning again.", "A tram bell sounds beyond the shop window.", "You watch the shadow of the tram move down the alley.", "She stamps your map with a tiny gold star.", "You find the street you meant to take.", "The detour has become the best part of the route." },
            new[] { "Rain Check", "A boundary can protect a friendship.", "Ren sends an invitation to the rooftop.", "You feel too tired to stay for long.", "You worry they will think you don't care.", "At the corner store Nia notices your hesitation.", "She says a rain check can be an act of care.", "You send the message before you can rewrite it.", "Their reply comes through before you finish putting your shoes away.", "You take a shorter walk through the neighborhood.", "The city feels familiar without demanding your attention.", "You make plans for another evening.", "Being close can include giving each other space." },
            new[] { "A Song for Tonight", "You can be understood without explaining everything.", "A tiny record shop is open near the station.", "The owner places three records on the counter.", "You choose a melody that feels like tonight.", "Ren arrives and recognizes the first notes.", "They tell you about hearing it on a difficult day.", "The room falls quiet between tracks.", "The song ends and neither of you rushes to speak.", "Ren stays to help return the records to their sleeves.", "You write the song title in your diary.", "The record shop turns its sign to closed.", "Shared quiet can be its own conversation." },
            new[] { "Someone's First Stop", "The person you became can welcome someone new.", "You notice a newcomer looking confused at the station.", "They are holding a map upside down.", "You remember feeling the same way.", "Sol asks if you know the way to the corner store.", "You turn the map the right way up.", "The shop is still open when you reach the corner.", "Nia brings out her familiar spare towel.", "The newcomer laughs at a joke about the rain.", "A spare postcard of the rooftop sits by the till.", "They promise to visit when they can.", "The city makes room for another story." },
            new[] { "The Next Stop", "Closeness grows through small moments, repeated.", "The station looks different after ten journeys.", "Nia, Ren, Sol and Imani have left notes for you.", "You collect them in the familiar corner store.", "Each note remembers something small you did.", "You take the postcards to the rooftop.", "{subject} {verb:set} the second chair beside the first.", "A train glows in the distance beyond the railing.", "You think about all the ordinary nights that mattered.", "Your friends arrive with tea and a paper lantern.", "The last train sounds its horn beyond the rooftop.", "You have built a little place in a big city." }
        };
        internal sealed class Fork
        {
            public readonly int Page;
            public readonly string Prompt;
            public readonly (string Label, string Outcome, string Ending) First;
            public readonly (string Label, string Outcome, string Ending) Second;

            public Fork(int page, string prompt,
                (string, string, string) first, (string, string, string) second)
            {
                Page = page;
                Prompt = prompt;
                First = first;
                Second = second;
            }
        }

        // Zero-based page positions. The next existing step gate unlocks the response.
        internal static readonly Fork[] Forks = {
            new Fork(1, "Nia looks tired. What do you do?",
                ("Offer company", "", ""), ("Bring a warm drink", "", "")),
            new Fork(4, "Ren goes quiet when their phone lights up. How do you respond?",
                ("Ask what happened", "Ren tells you a friend moved away without saying goodbye. You let them finish before you speak.",
                    "Ren leaves the second chair out for tomorrow.\n\nMoral: A good question gives someone room to tell their own story."),
                ("Share the quiet", "You leave the question unasked. After a while Ren puts their phone down and points out a constellation.",
                    "Ren asks if you can watch the sky together again.\n\nMoral: Someone can feel understood without telling you everything.")),
            new Fork(4, "Your message is open. How do you start?",
                ("Say you miss them", "You send it. A while later: ‘I missed you too. I thought I waited too long.’",
                    "There is a new voice note waiting when you get home.\n\nMoral: Vulnerability can give someone else permission to be honest."),
                ("Share a memory", "You send a photo of the old station mural. The reply comes back: ‘I forgot we used to meet there.’",
                    "They send you their own photo from the same day.\n\nMoral: A shared memory can make it easier to start again.")),
            new Fork(4, "The train is delayed. A tired traveler sits nearby.",
                ("Make room", "You move your bag off the bench. The traveler sits and finally closes their eyes.",
                    "The traveler wakes when the train pulls in and thanks you for the seat.\n\nMoral: Making room can be enough help."),
                ("Check the timetable", "Sol helps you find the new departure time. You pass it along, and the traveler stops watching the clock.",
                    "You board knowing one less person had to wait in uncertainty.\n\nMoral: Sometimes the kindest thing you can offer is clarity.")),
            new Fork(5, "A child is watching the lanterns, empty-handed.",
                ("Give your lantern", "The child takes your lantern to show their family. The torn corner throws a little star on the ground.",
                    "You walk home without a lantern, still looking for that little star.\n\nMoral: A gift can matter more than keeping something perfect."),
                ("Make one together", "You ask the child to choose a ribbon. Ren holds the paper while you show them how to fold it.",
                    "The child tells everyone they made it themselves.\n\nMoral: Helping someone make something can mean more than handing it to them.")),
            new Fork(4, "Imani asks whether the unfamiliar alley is worth a detour.",
                ("Write a memory", "You add the rain, the tram shelter, and Imani’s stubborn door to an empty page.",
                    "Imani keeps your page in a diary for the next person who gets lost.\n\nMoral: An imperfect detour can leave something worth sharing."),
                ("Ask for her story", "Imani shows you a photo of the first evening the shelter became a bookshop.",
                    "You leave with directions and the name of the street she grew up on.\n\nMoral: Curiosity can turn a quick stop into a connection.")),
            new Fork(4, "You want to see Ren, but the evening already feels long.",
                ("Take a rain check", "Ren replies: ‘Rest up. I’ll keep the chair for you.’ You finally let yourself put the phone down.",
                    "You make a plan for a day when you can really be there.\n\nMoral: A clear boundary gives a friendship something it can rely on."),
                ("Offer ten minutes", "Ren meets you at the steps with tea to go. They check the time before you have to.",
                    "You get home with energy left and a smile you didn’t expect.\n\nMoral: You can offer what you have without promising more.")),
            new Fork(4, "Ren says the song reminds them of a difficult day.",
                ("Listen a little longer", "You let the record play. When the song ends, Ren says what they were trying to say all evening.",
                    "You write down the song title so you can remember the moment.\n\nMoral: Listening makes room for what a quick answer might miss."),
                ("Share a song back", "You choose a song that carried you through your own hard day. Ren listens with you.",
                    "Ren asks for the title before you go.\n\nMoral: Sharing a little of yourself can make it easier for someone else to open up.")),
            new Fork(4, "The newcomer needs to find the corner store.",
                ("Walk beside them", "You point out the mural on the way. By the time you get to Nia’s, they’re telling you about home.",
                    "They bring a friend to the shop the next evening.\n\nMoral: Being welcomed makes it easier to welcome someone else."),
                ("Mark their map", "You circle the shop, then hand back the map. They smile and choose the longer route past the lights.",
                    "Later, they show you a new shortcut they found on their own.\n\nMoral: Good help leaves someone free to find their own way.")),
            new Fork(7, "There is one blank postcard left. Who should read it?",
                ("Write to your friends", "You write down the small things they did that mattered. On the roof, you read one aloud and pass the card around.",
                    "They leave the second chair open as the city lights come on.\n\nMoral: Tell people what their presence has meant while you have the chance."),
                ("Write to a stranger", "You tuck the card behind the station map: ‘If you’re new here, there’s a light on at the corner store.’",
                    "On your way home, you see someone stop to read it.\n\nMoral: The kindness you received can become a beginning for someone else."))
        };

        public static string Pronoun(int choice) => choice == 0 ? "She" : choice == 1 ? "He" : "They";
        public static string Page(int story, int page, int pronoun, JourneyProgress.CornerChoice choice = JourneyProgress.CornerChoice.None, int episodeChoice = 0)
        {
            if (choice != JourneyProgress.CornerChoice.None)
            {
                bool company = choice == JourneyProgress.CornerChoice.Company;
                if (story == 0 && page == 1) return company
                    ? "You decide to offer Nia some company."
                    : "You decide to bring Nia a warm drink and give her a moment.";
                if (story == 0 && page == 2) return company
                    ? "You ask if Nia wants company. She pulls out a stool. ‘Yes. Just for a minute.’"
                    : "You slide a warm drink across the counter and step away. Nia wraps her hands around it and lets out a breath.";
                if (story == 0 && page == 3) return company
                    ? "Nia turns the radio down. You listen while she tells you about the night shift."
                    : "You browse the postcards. When Nia is ready, she calls you back to the counter.";
                if (story == 0 && page == 11) return company
                    ? "On your postcard: ‘Thanks for asking.’\n\nMoral: Ask what someone needs, then listen to the answer."
                    : "Nia draws a mug on your postcard. ‘Thanks for the quiet.’\n\nMoral: Giving someone space can be a way of staying close.";
                if (story == 1 && page == 0) return company
                    ? "On the rooftop, there are two stools. You remember the one Nia pulled out for you."
                    : "You bring a warm drink to the rooftop. It reminds you of that quiet moment with Nia.";
            }
            var fork = Forks[story];
            if (story != 0 && episodeChoice != 0)
            {
                var selected = episodeChoice == 1 ? fork.First : fork.Second;
                if (page == fork.Page) return $"You decide: {selected.Label.ToLowerInvariant()}.";
                if (page == fork.Page + 1) return selected.Outcome;
                if (page == 11) return selected.Ending;
            }
            var entry = Stories[story];
            return page == 11 ? entry[1] : System.Text.RegularExpressions.Regex.Replace(entry[page + 2].Replace("{subject}", Pronoun(pronoun)), @"\{verb:(\w+)\}", match => pronoun == 2 ? match.Groups[1].Value : match.Groups[1].Value + "s");
        }
    }
}

