using System;
using System.IO;
using System.Threading.Tasks;
using Dustline.Core;
using Dustline.Online;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class BugUploadTests
    {
        static readonly DateTime Noon = new DateTime(2026, 12, 25, 12, 0, 0);

        FakeServer server;
        FakeBackend line;
        OnlineSession session;
        BugUpload upload;
        string root;

        [SetUp]
        public void SetUp()
        {
            root = Path.Combine(Path.GetTempPath(), "dustline-bugs-" + Guid.NewGuid().ToString("N"));
            server = new FakeServer();
            line = new FakeBackend(server);
            session = new OnlineSession(line, "a", "0.7.0", "test", _ => Task.CompletedTask);
            session.Connect().Wait();
            upload = new BugUpload(session, root);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(root))
                Directory.Delete(root, true);
        }

        string Report(string note, byte[] jpg = null, int minute = 0)
        {
            string folder = BugReportStore.Write(root, Noon.AddMinutes(minute), "text of " + note, null);
            BugUpload.Queue(folder, new BugReportIn { note = note, text = "text of " + note, map = "Camp", at = 5 }, jpg);
            return folder;
        }

        [Test]
        public void Report_GoesUpOnce_AndStaysOnTheDevice()
        {
            string folder = Report("one", new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 });
            Assert.IsTrue(upload.Next().Result);
            Assert.AreEqual(1, server.Bugs.Count);
            Assert.AreEqual("one", server.Bugs[0].note);
            StringAssert.StartsWith("/9j/", server.Bugs[0].picture);
            Assert.IsFalse(BugUpload.Waits(folder));
            Assert.IsFalse(File.Exists(Path.Combine(folder, BugUpload.PictureFile)));
            Assert.IsTrue(File.Exists(Path.Combine(folder, BugReportStore.TextFile)));
            Assert.IsFalse(upload.Next().Result);
            Assert.AreEqual(1, server.Bugs.Count);
        }

        [Test]
        public void ReportsFromBefore_AreNeverSent()
        {
            BugReportStore.Write(root, Noon, "nothing is sent, the window said", new byte[] { 1 });
            Assert.IsFalse(upload.Next().Result);
            Assert.AreEqual(0, server.Bugs.Count);
        }

        [Test]
        public void ALostLine_KeepsTheReport_AndTheGameOnline()
        {
            string folder = Report("one");
            line.Down = true;
            Assert.IsFalse(upload.Next().Result);
            Assert.IsTrue(BugUpload.Waits(folder));
            Assert.IsTrue(session.IsOnline, "a slow picture must not bring up the connection screen");
            line.Down = false;
            // the server has it, only the answer is lost
            line.LoseAnswers = 1;
            Assert.IsFalse(upload.Next().Result);
            Assert.IsTrue(new BugUpload(session, root).Next().Result, "also after a restart");
            Assert.AreEqual(1, server.Bugs.Count);
        }

        [Test]
        public void APictureThatNeverGetsThrough_IsLeftOut()
        {
            Report("one", new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 });
            line.Down = true;
            for (int i = 0; i < 3; i++)
                Assert.IsFalse(upload.Next().Result);
            line.Down = false;
            Assert.IsTrue(upload.Next().Result);
            Assert.AreEqual("", server.Bugs[0].picture);
        }

        [Test]
        public void WhatTheServerRefuses_DoesNotBlockTheNext()
        {
            string big = Report("big", new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }), bad = Report("bad", null, 1), good = Report("good", null, 2);
            server.BugAnswer = r => r.picture.Length > 0 ? Codes.TooBig : r.note == "bad" ? Codes.BadInput : null;
            Assert.IsFalse(upload.Next().Result);
            Assert.IsTrue(upload.Next().Result, "without the picture");
            Assert.IsFalse(upload.Next().Result);
            Assert.IsFalse(BugUpload.Waits(bad));
            Assert.IsTrue(upload.Next().Result);
            Assert.AreEqual(2, server.Bugs.Count);

            string later = Report("later", null, 3);
            server.BugAnswer = _ => Codes.Limit;
            Assert.IsFalse(upload.Next().Result);
            Assert.IsTrue(BugUpload.Waits(later), "goes up another day");
        }

        [Test]
        public void LongText_KeepsTheFactsAndTheNewestErrors()
        {
            string text = BugUpload.Shorten("facts" + new string('x', 90000) + "newest");
            Assert.AreEqual(BugUpload.MaxText, text.Length);
            StringAssert.StartsWith("facts", text);
            StringAssert.EndsWith("newest", text);
            Assert.AreEqual("short", BugUpload.Shorten("short"));
        }

        [Test]
        public void Picture_IsASmallJpg()
        {
            var shot = new Texture2D(2400, 1080, TextureFormat.RGB24, false);
            var read = new Texture2D(2, 2);
            try
            {
                byte[] jpg = BugUpload.Jpg(shot);
                StringAssert.StartsWith("/9j/", Convert.ToBase64String(jpg));
                Assert.IsTrue(read.LoadImage(jpg));
                Assert.AreEqual(1280, read.width);
                Assert.AreEqual(576, read.height);
                Assert.IsNull(BugUpload.Jpg(null));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(shot);
                UnityEngine.Object.DestroyImmediate(read);
            }
        }
    }
}
