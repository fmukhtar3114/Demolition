using System.Collections.Generic;
using System.Linq;
using Demolition.EditorTools;
using NUnit.Framework;

namespace Demolition.Tests
{
    public class JobTests
    {
        [Test]
        public void RngMatchesPrototypeMulberry32()
        {
            var r = new Rng(9173);
            Assert.AreEqual(0.35099058668129146, r.Next(), 1e-15);
            Assert.AreEqual(0.9018695333506912, r.Next(), 1e-15);
            Assert.AreEqual(0.3949889154173434, r.Next(), 1e-15);
        }

        static IEnumerable<int> AllJobs => Enumerable.Range(1, 20);

        /// <summary>Documented solution gives 3 stars (also on nudged replays), replays identically, one charge fewer always fails.</summary>
        [TestCaseSource(nameof(AllJobs))]
        public void JobIsSolvedAndTight(int number)
        {
            var cat = JobHarness.LoadCatalog();
            Assert.NotNull(cat, "Job catalog missing");
            int li = cat.jobs.FindIndex(j => j.number == number);
            var rep = JobHarness.Verify(cat.jobs[li], li, false);
            Assert.IsTrue(rep.ok, JobHarness.Format(rep));
        }
    }
}
