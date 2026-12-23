using System;
using System.Collections.Generic;
using NUnit.Framework;
using TinyWorkshop.QuestCore;
namespace TinyWorkshop.Tests
{
    public sealed class QuestIteratorTests
    {
        static List<Objective> Walk(IQuestIterator it)
        {
            var visited = new List<Objective>();
            while (it.HasNext())
                visited.Add(it.Next());
            return visited;
        }
        [Test]
        public void VisitsLeavesDepthFirstInOrder()
        {
            Objective a = new ProduceObjective(1), b = new CollectObjective(1), c = new DeliverObjective(1), d = new ProduceObjective(1);
            var tree = new QuestGroup(a, new QuestGroup(b, new QuestGroup(c)), d);
            CollectionAssert.AreEqual(new[] { a, b, c, d }, Walk(tree.CreateIterator()));
        }
        [Test]
        public void EmptyGroupsAreSkipped()
        {
            var leaf = new ProduceObjective(1);
            var tree = new QuestGroup(new QuestGroup(), leaf, new QuestGroup(new QuestGroup()));
            CollectionAssert.AreEqual(new[] { leaf }, Walk(tree.CreateIterator()));
            Assert.IsFalse(new QuestGroup().CreateIterator().HasNext());
        }
        [Test]
        public void NextPastTheEndThrows()
        {
            var it = new QuestGroup(new ProduceObjective(1)).CreateIterator();
            it.Next();
            Assert.IsFalse(it.HasNext());
            Assert.Throws<InvalidOperationException>(() => it.Next());
        }
        [Test]
        public void HasNextDoesNotAdvanceAndIteratorsAreIndependent()
        {
            Objective a = new ProduceObjective(1), b = new CollectObjective(1);
            var tree = new QuestGroup(new QuestGroup(a), b);
            var first = tree.CreateIterator();
            var second = tree.CreateIterator();
            Assert.IsTrue(first.HasNext());
            Assert.IsTrue(first.HasNext());
            Assert.AreSame(a, first.Next());
            Assert.AreSame(b, first.Next());
            Assert.AreSame(a, second.Next());
        }
        [Test]
        public void QuestListsItsObjectivesAndCountsOnlyLeavesForProgress()
        {
            var bus = new GameEventPublisher();
            using (var quest = new WorkshopQuest(bus, 1))
            {
                var goals = Walk(quest.CreateIterator());
                Assert.AreEqual(3, goals.Count);
                Assert.AreEqual(GameEventKind.PartProduced, goals[0].Kind);
                Assert.AreEqual(GameEventKind.PartCollected, goals[1].Kind);
                Assert.AreEqual(GameEventKind.PartDelivered, goals[2].Kind);
                quest.Start();
                Assert.AreEqual(0, quest.ProgressPercent);
                bus.Publish(new GameEvent(GameEventKind.PartProduced, 1));
                Assert.AreEqual(33, quest.ProgressPercent);
                bus.Publish(new GameEvent(GameEventKind.PartCollected, 1));
                Assert.AreEqual(67, quest.ProgressPercent);
                bus.Publish(new GameEvent(GameEventKind.PartDelivered, 1));
                Assert.AreEqual(100, quest.ProgressPercent);
                Assert.AreEqual("Completed", quest.StateName);
            }
        }
    }
}
