using System;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace AslRecognition.Tests
{
    public class AslProtocolTests
    {
        [Test]
        public void SetModeCommand_Words()
        {
            var json = JObject.Parse(AslProtocol.SetModeCommand(AslMode.Words));
            Assert.AreEqual("set_mode", (string)json["type"]);
            Assert.AreEqual("words", (string)json["mode"]);
        }

        [Test]
        public void Parse_Hello()
        {
            var msg = AslProtocol.Parse(
                "{\"type\":\"hello\",\"protocol\":1,\"labels\":{\"alphabet\":[\"A\",\"B\"],\"words\":[\"Hello\"]},\"sequence_length\":30}");
            Assert.AreEqual(AslMessageType.Hello, msg.Type);
            Assert.AreEqual(1, msg.Hello.Protocol);
            CollectionAssert.AreEqual(new[] { "A", "B" }, msg.Hello.AlphabetLabels);
            CollectionAssert.AreEqual(new[] { "Hello" }, msg.Hello.WordsLabels);
            Assert.AreEqual(30, msg.Hello.SequenceLength);
        }

        [Test]
        public void Parse_AlphabetResult()
        {
            var msg = AslProtocol.Parse(
                "{\"type\":\"result\",\"mode\":\"alphabet\",\"label\":\"A\",\"confidence\":0.97,\"hand_present\":true," +
                "\"buffer_fill\":0,\"hands\":[[[0.1,0.2],[0.3,0.4]]],\"pose\":null,\"latency_ms\":35.5}");
            Assert.AreEqual(AslMessageType.Result, msg.Type);
            var p = msg.Prediction;
            Assert.AreEqual(AslMode.Alphabet, p.Mode);
            Assert.AreEqual("A", p.Label);
            Assert.AreEqual(0.97f, p.Confidence, 1e-5f);
            Assert.IsTrue(p.HandPresent);
            Assert.AreEqual(1, p.Hands.Count);
            Assert.AreEqual(0.3f, p.Hands[0][1].x, 1e-5f);
            Assert.AreEqual(0.4f, p.Hands[0][1].y, 1e-5f);
            Assert.IsNull(p.Pose);
            Assert.AreEqual(35.5f, p.LatencyMs, 1e-4f);
        }

        [Test]
        public void Parse_WordsResult_NullLabelWithPose()
        {
            var msg = AslProtocol.Parse(
                "{\"type\":\"result\",\"mode\":\"words\",\"label\":null,\"confidence\":0.0,\"hand_present\":false," +
                "\"buffer_fill\":12,\"hands\":[],\"pose\":[[0.5,0.5]],\"latency_ms\":40}");
            var p = msg.Prediction;
            Assert.AreEqual(AslMode.Words, p.Mode);
            Assert.IsNull(p.Label);
            Assert.AreEqual(12, p.BufferFill);
            Assert.AreEqual(0, p.Hands.Count);
            Assert.AreEqual(1, p.Pose.Length);
        }

        [Test]
        public void Parse_ResultWithoutOptionalKeys()
        {
            var p = AslProtocol.Parse(
                "{\"type\":\"result\",\"mode\":\"alphabet\",\"label\":\"B\",\"confidence\":0.5}").Prediction;
            Assert.AreEqual(0, p.Hands.Count);
            Assert.IsNull(p.Pose);
            Assert.IsFalse(p.HandPresent);
        }

        [Test]
        public void Parse_Error()
        {
            var msg = AslProtocol.Parse("{\"type\":\"error\",\"message\":\"invalid JPEG frame\"}");
            Assert.AreEqual(AslMessageType.Error, msg.Type);
            Assert.AreEqual("invalid JPEG frame", msg.Error);
        }

        [TestCase("not json")]
        [TestCase("[1,2]")]
        [TestCase("{\"type\":\"reboot\"}")]
        [TestCase("{\"type\":\"result\",\"mode\":\"numbers\",\"label\":\"A\",\"confidence\":1}")]
        public void Parse_Invalid_Throws(string json)
        {
            Assert.Throws<FormatException>(() => AslProtocol.Parse(json));
        }

        [TestCase("Importing libraries (Python 3.11.4 at C:\\Python311\\python.exe)...", ServerStartupStage.ImportingLibraries)]
        [TestCase("Loading models... (imports took 7.7s)", ServerStartupStage.LoadingModels)]
        [TestCase("ASL_SERVER_READY port=50493", ServerStartupStage.Ready)]
        [TestCase("Parent process 1 exited, shutting down.", ServerStartupStage.None)]
        [TestCase("", ServerStartupStage.None)]
        [TestCase(null, ServerStartupStage.None)]
        public void ParseStartupLine(string line, ServerStartupStage expected)
        {
            Assert.AreEqual(expected, AslProtocol.ParseStartupLine(line));
        }
    }
}
