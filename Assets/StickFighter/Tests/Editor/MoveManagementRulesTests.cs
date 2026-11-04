using System;
using System.IO;
using NUnit.Framework;

namespace StickFighter.Tests
{
    public sealed class MoveManagementRulesTests
    {
        [Test]
        public void CopyDeleteAndAssignment_PreserveMoveIdentityAndOnlyChangeConfirmedData()
        {
            string parent = Path.GetFullPath(Path.GetTempPath());
            string path = Path.GetFullPath(Path.Combine(parent, "StickFighter-Management-" + Guid.NewGuid().ToString("N")));
            Assert.That(Path.GetDirectoryName(path), Is.EqualTo(parent.TrimEnd(Path.DirectorySeparatorChar)));
            try { Assert.DoesNotThrow(() => MoveManagementChecks.Run(path)); }
            finally { if (Directory.Exists(path)) Directory.Delete(path, true); }
        }
    }
}
