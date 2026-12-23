using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Lighthouse.Backend.Modules.Access.Domain;

namespace Lighthouse.Backend.Tests.Modules.Access.Domain
{
    /// <summary>
    /// The text of an API key: making a new one, and telling a new one, an old one and anything else apart. What a key
    /// answers about itself is read from its text properties, whatever they are called.
    /// </summary>
    [TestFixture]
    public class ApiKeyTextTest
    {
        private const int Seed = 20261223;

        private const int HowManyTexts = 1000;

        private const string Hex = "0123456789abcdef";

        private const string Base64UrlLetters = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_";

        private const string LettersNoIdHas = "ghijklmnopqrstuvwxyz";

        private const string InNoKey = "+/= .é";

        private const BindingFlags AnyVisibility = BindingFlags.Public | BindingFlags.NonPublic;

        private enum Kind
        {
            New,
            Old,
            NoKey,
        }

        private sealed record Sample(string Text, Kind Kind, string How);

        [Test]
        public void Every_text_is_read_as_the_kind_of_key_it_was_built_as()
        {
            var random = new Random(Seed);

            var misread = Enumerable.Range(0, HowManyTexts)
                .Select(number => ASample(number, random))
                .Where(sample => KindReadFrom(sample.Text) != sample.Kind)
                .Select(sample => $"{sample.How}: '{sample.Text}' was read as {KindReadFrom(sample.Text)}, not {sample.Kind}")
                .ToList();

            Assert.That(misread, Is.Empty, $"WHAT: {misread.Count} of {HowManyTexts} texts were misread (seed {Seed}), the first: {misread.FirstOrDefault()}. WHY: a new key read as old is checked the slow way, and an old one read as new or refused stops working. HOW: read by position and length, never by splitting at '_' or by the start alone.");
        }

        [TestCase(null)]
        [TestCase("")]
        public void Nothing_is_read_as_no_key(string? nothing)
        {
            Assert.That(KindReadFrom(nothing), Is.EqualTo(Kind.NoKey), "WHAT: a missing text was read as a key. WHY: a request without a key must simply be refused. HOW: answer nothing for a missing or empty text.");
        }

        [Test]
        public void A_key_that_was_just_made_is_read_back_with_its_id_and_its_fast_hash()
        {
            const int howMany = 200;
            var texts = Enumerable.Range(0, howMany).Select(_ => TextOf(MakeAKey())).ToList();

            Assert.That(texts, Is.All.Match(@"^lh_[0-9a-f]{16}_[A-Za-z0-9_-]{43}\z"), "WHAT: a made key does not have the form lh_<16 lowercase hex characters>_<43 characters>. WHY: only that form is read back as a new key. HOW: make the ID from 8 random bytes and the secret from 32.");
            using (Assert.EnterMultipleScope())
            {
                Assert.That(texts.Select(IdIn).Distinct().Count(), Is.EqualTo(howMany), "WHAT: two made keys share an ID. WHY: a key is found by it. HOW: draw every ID at random.");
                Assert.That(texts.Select(SecretIn).Distinct().Count(), Is.EqualTo(howMany), "WHAT: two made keys share a secret. WHY: a secret that repeats can be guessed. HOW: draw every secret at random.");
                Assert.That(texts.Where(text => !WhatItAnswers(Read(text)).Contains(IdIn(text))), Is.Empty, "WHAT: a made key is read back without its ID. WHY: signing in looks the key up by it. HOW: answer the 16 characters after lh_.");
                Assert.That(texts.Where(text => !WhatItAnswers(Read(text)).Contains(FastHashOf(text))), Is.Empty, "WHAT: a made key is read back without the SHA-256 of its whole text, in Base64. WHY: that is what a stored key is compared with. HOW: hash the whole text as it was sent.");
            }
        }

        [Test]
        public void Printing_a_key_shows_neither_its_text_nor_its_fast_hash()
        {
            var key = MakeAKey();
            var text = TextOf(key);

            var printed = key.ToString();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(printed, Does.Not.Contain(SecretIn(text)), "WHAT: printing a key shows its secret. WHY: a key that lands in a log can be used by whoever reads the log. HOW: print a fixed text instead.");
                Assert.That(printed, Does.Not.Contain(FastHashOf(text)), "WHAT: printing a key shows its fast hash. WHY: neither belongs in a log. HOW: print a fixed text instead.");
            }
        }

        // The kinds take turns, so each of them comes up however the random numbers fall.
        private static Sample ASample(int number, Random random) => (number % 12) switch
        {
            0 => new Sample(ANewKey(random), Kind.New, "a new key"),
            1 => new Sample(ANewKeyWithUnderscoresInItsSecret(random), Kind.New, "a new key with _ in its secret"),
            2 => new Sample(AnOldKey(random), Kind.Old, "an old key"),
            3 => new Sample($"lh_{AnOldKey(random)[3..]}", Kind.Old, "an old key that starts with lh_"),
            4 => new Sample(AnOldKeyShapedLikeANewOne(random), Kind.Old, "an old key with _ where a new one has it"),
            5 => new Sample(WithoutOneCharacter(AnyKey(random), random), Kind.NoKey, "a key without one character"),
            6 => new Sample(WithOneCharacterMore(AnyKey(random), random), Kind.NoKey, "a key with one character more"),
            7 => new Sample(WithACapitalInItsId(ANewKey(random), random), Kind.NoKey, "a new key with an uppercase letter in its ID"),
            8 => new Sample(ReplaceAt(ANewKey(random), random.Next(3, 19), LettersNoIdHas[random.Next(LettersNoIdHas.Length)]), Kind.NoKey, "a new key with a lowercase letter in its ID that is no hex digit"),
            9 => new Sample(ReplaceAt(ANewKey(random), 19, AnotherLetterThan('_', random)), Kind.NoKey, "a new key without its second _"),
            10 => new Sample(WithAnotherStart(ANewKey(random), random), Kind.NoKey, "a text as long as a new key that does not start with lh_"),
            _ => new Sample(WithACharacterNoKeyHas(AnyKey(random), random), Kind.NoKey, "a key with a character no key has"),
        };

        private static string AnyKey(Random random) => random.Next(2) == 0 ? ANewKey(random) : AnOldKey(random);

        private static string ANewKey(Random random) => $"lh_{Letters(Hex, 16, random)}_{Letters(Base64UrlLetters, 43, random)}";

        private static string ANewKeyWithUnderscoresInItsSecret(Random random) => ReplaceAt(ReplaceAt(ANewKey(random), random.Next(20, 63), '_'), 20, '_');

        private static string AnOldKey(Random random)
        {
            var bytes = new byte[32];
            random.NextBytes(bytes);
            return Convert.ToBase64String(bytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');
        }

        private static string AnOldKeyShapedLikeANewOne(Random random) => $"lh_{Letters(Hex, 16, random)}_{Letters(Base64UrlLetters, 23, random)}";

        private static string WithoutOneCharacter(string key, Random random) => key.Remove(random.Next(key.Length), 1);

        private static string WithOneCharacterMore(string key, Random random) => key.Insert(random.Next(key.Length + 1), Letters(Base64UrlLetters, 1, random));

        private static string WithACapitalInItsId(string key, Random random) => ReplaceAt(key, random.Next(3, 19), "ABCDEF"[random.Next(6)]);

        private static string WithAnotherStart(string key, Random random)
        {
            var position = random.Next(3);
            return ReplaceAt(key, position, AnotherLetterThan(key[position], random));
        }

        private static char AnotherLetterThan(char letter, Random random) => Letters(Base64UrlLetters.Replace($"{letter}", string.Empty), 1, random)[0];

        private static string WithACharacterNoKeyHas(string key, Random random) => ReplaceAt(key, random.Next(key.Length), InNoKey[random.Next(InNoKey.Length)]);

        private static string ReplaceAt(string text, int position, char character) => $"{text[..position]}{character}{text[(position + 1)..]}";

        private static string Letters(string from, int howMany, Random random) => new([.. Enumerable.Range(0, howMany).Select(_ => from[random.Next(from.Length)])]);

        private static Kind KindReadFrom(string? text)
        {
            var read = Read(text);
            if (read is null)
            {
                return Kind.NoKey;
            }

            return WhatItAnswers(read).Contains(IdIn(text!)) ? Kind.New : Kind.Old;
        }

        private static string IdIn(string text) => text.Substring(3, 16);

        private static string SecretIn(string text) => text[20..];

        private static string FastHashOf(string text) => Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

        private static string TextOf(object key)
            => WhatItAnswers(key).SingleOrDefault(answer => answer.Length == 63) ?? "the made key does not answer its text";

        private static object MakeAKey() => Call("Make") ?? "no key was made";

        private static object? Read(string? text) => Call("Read", text);

        private static object? Call(string name, params object?[] arguments)
        {
            var home = typeof(ApiKeyWithPermissions).Assembly.GetType("Lighthouse.Backend.Modules.Access.Domain.ApiKeyText");
            Assert.That(home, Is.Not.Null, "WHAT: nothing in Access makes and reads the text of a key. WHY: one place must know both forms, or making and reading drift apart. HOW: add ApiKeyText to the Domain of Access.");
            var method = home!.GetMethod(name, AnyVisibility | BindingFlags.Static);
            Assert.That(method, Is.Not.Null, $"WHAT: ApiKeyText has no static {name}. WHY: making and reading a key are its two jobs. HOW: add {name}.");
            return method!.Invoke(null, BindingFlags.Default, null, arguments, CultureInfo.InvariantCulture);
        }

        private static List<string> WhatItAnswers(object? key)
            => [.. (key?.GetType().GetProperties(AnyVisibility | BindingFlags.Instance) ?? [])
                .Where(property => property.PropertyType == typeof(string) && property.GetIndexParameters().Length == 0)
                .Select(property => (string?)property.GetValue(key))
                .OfType<string>()];
    }
}
