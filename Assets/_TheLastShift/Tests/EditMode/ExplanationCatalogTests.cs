using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TheLastShift.Progression;

namespace TheLastShift.Tests
{
    public sealed class ExplanationCatalogTests
    {
        [TestCase("power_restored", "fuse_branches")]
        [TestCase("keypad_solved", "date_code")]
        [TestCase("device_restored", "closed_circuit")]
        [TestCase("recognition_accepted", "ai_confidence")]
        [TestCase("analysis_verified", "independent_sources")]
        public void PuzzleFactsOpenTheirCard(string fact, string card) =>
            Assert.That(ExplanationCatalog.ForTrigger(fact).Id, Is.EqualTo(card));

        [TestCase("flashlight")]
        [TestCase("fuse_01")]
        [TestCase("mission_completed/PowerFailure")]
        [TestCase("")]
        [TestCase(null)]
        public void OtherFactsHaveNoCard(string fact) =>
            Assert.That(ExplanationCatalog.ForTrigger(fact), Is.Null);

        [Test]
        public void EveryCardIsCompleteAndUnique()
        {
            var ids = new HashSet<string>();
            var triggers = new HashSet<string>();
            int order = -1;
            foreach (var card in ExplanationCatalog.All)
            {
                Assert.That(ids.Add(card.Id) && triggers.Add(card.Trigger), Is.True, card.Id);
                Assert.That(card.Order, Is.GreaterThan(order), card.Id);
                order = card.Order;
                foreach (var text in new[] { card.Title, card.WhatYouDid, card.Concept, card.RealWorld, card.Criterion })
                    Assert.That(string.IsNullOrWhiteSpace(text), Is.False, card.Id);
                // Đủ ngắn để vừa thẻ 940x600 ở cỡ chữ 21.
                Assert.That(card.WhatYouDid.Length + card.Concept.Length + card.RealWorld.Length, Is.LessThan(820), card.Id);
            }
        }

        [Test]
        public void CardsUseCriteriaFromLearningAssessment()
        {
            foreach (var card in ExplanationCatalog.All)
                foreach (var part in card.Criterion.Split('·'))
                    Assert.That(Regex.IsMatch(part.Trim(), @"^(STEM|LOG|AI)-0\d$"), Is.True, card.Id + ": " + part);
        }

        [Test]
        public void QueueShowsEachCardOnce()
        {
            var queue = new ExplanationQueue();
            Assert.That(queue.Offer("power_restored"), Is.True);
            Assert.That(queue.Offer("power_restored"), Is.False);
            Assert.That(queue.Offer("flashlight"), Is.False);
            Assert.That(queue.Count, Is.EqualTo(1));
            Assert.That(queue.Advance(), Is.Null);
            Assert.That(queue.Offer("power_restored"), Is.False);
            Assert.That(queue.Seen, Is.EqualTo(new[] { "fuse_branches" }));
        }

        [Test]
        public void SimultaneousCardsFollowLessonOrder()
        {
            // SubmitCore ghi recognition_accepted trước device_restored; thẻ mạch điện vẫn hiện trước.
            var queue = new ExplanationQueue();
            queue.Offer("recognition_accepted");
            queue.Offer("device_restored");
            Assert.That(queue.Current.Id, Is.EqualTo("closed_circuit"));
            Assert.That(queue.Advance().Id, Is.EqualTo("ai_confidence"));
        }

        [Test]
        public void NewCardNeverReplacesTheOneOnScreen()
        {
            var queue = new ExplanationQueue();
            queue.Offer("analysis_verified");
            queue.MarkShowing();
            queue.Offer("power_restored");
            Assert.That(queue.Current.Id, Is.EqualTo("independent_sources"));
            Assert.That(queue.Advance().Id, Is.EqualTo("fuse_branches"));
        }
    }
}
