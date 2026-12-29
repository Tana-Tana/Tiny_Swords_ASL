using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace AslRecognition
{
    /// <summary>Wire format v2 shared with ASLServer~/asl_server/protocol.py.</summary>
    public static class AslProtocol
    {
        public const int Version = 2;

        /// <summary>Maps a server stdout line to a startup stage. Prefixes match main() in server.py.</summary>
        public static ServerStartupStage ParseStartupLine(string line)
        {
            if (string.IsNullOrEmpty(line)) return ServerStartupStage.None;
            if (line.StartsWith("ASL_SERVER_READY port=", StringComparison.Ordinal)) return ServerStartupStage.Ready;
            if (line.StartsWith("Warming up", StringComparison.Ordinal)) return ServerStartupStage.WarmingUp;
            if (line.StartsWith("Loading models", StringComparison.Ordinal)) return ServerStartupStage.LoadingModels;
            if (line.StartsWith("Importing libraries", StringComparison.Ordinal)) return ServerStartupStage.ImportingLibraries;
            return ServerStartupStage.None;
        }

        public static string SetModeCommand(AslMode mode) =>
            new JObject { ["type"] = "set_mode", ["mode"] = mode.ToWire() }.ToString(Formatting.None);

        public static AslServerMessage Parse(string json)
        {
            JObject obj;
            try
            {
                obj = JObject.Parse(json);
            }
            catch (JsonReaderException e)
            {
                throw new FormatException($"Invalid server message: {e.Message}", e);
            }

            switch ((string)obj["type"])
            {
                case "hello":
                    var labels = obj["labels"];
                    return AslServerMessage.ForHello(new AslHello(
                        (int)obj["protocol"],
                        labels["alphabet"].Values<string>().ToArray(),
                        labels["words"].Values<string>().ToArray(),
                        obj["words"] is JObject words ? ParseWordsCalibration(words) : null));
                case "result":
                    return AslServerMessage.ForResult(ParsePrediction(obj));
                case "error":
                    return AslServerMessage.ForError((string)obj["message"]);
                default:
                    throw new FormatException($"Unknown server message type: {obj["type"]}");
            }
        }

        private static AslPrediction ParsePrediction(JObject obj)
        {
            if (!AslModeExtensions.TryParseWire((string)obj["mode"], out var mode))
                throw new FormatException($"Unknown mode: {obj["mode"]}");

            var hands = obj["hands"] is JArray handArray
                ? handArray.Select(ParsePoints).ToArray()
                : Array.Empty<Vector2[]>();
            var pose = obj["pose"] is JArray poseArray ? ParsePoints(poseArray) : null;

            return new AslPrediction(
                mode,
                (string)obj["label"],
                (float?)obj["confidence"] ?? 0f,
                (bool?)obj["hand_present"] ?? false,
                (int?)obj["buffer_fill"] ?? 0,
                hands,
                pose,
                (float?)obj["latency_ms"] ?? 0f,
                (bool?)obj["segment_active"] ?? false,
                obj["word"] is JObject word ? ParseWordSegment(word) : null);
        }

        private static AslWordsCalibration ParseWordsCalibration(JObject words) =>
            new AslWordsCalibration(
                (string)words["none_label"],
                (int?)words["labels_version"] ?? 0,
                (int?)words["max_segment_frames"] ?? 64,
                words["thresholds"] is JObject thresholds
                    ? thresholds.Properties().ToDictionary(p => p.Name, p => (float)p.Value)
                    : new Dictionary<string, float>(),
                words["confusers"] is JObject confusers
                    ? confusers.Properties().ToDictionary(
                        p => p.Name, p => (IReadOnlyList<string>)p.Value.Values<string>().ToArray())
                    : new Dictionary<string, IReadOnlyList<string>>());

        private static AslWordSegment ParseWordSegment(JObject word) =>
            new AslWordSegment(
                word["logits"].Values<float>().ToArray(),
                word["top"].Select(c => new AslWordCandidate((string)c[0], (float)c[1])).ToArray(),
                (int?)word["frames"] ?? 0,
                (bool?)word["partial"] ?? false,
                (int?)word["segment"] ?? 0);

        private static Vector2[] ParsePoints(JToken points) =>
            points.Select(p => new Vector2((float)p[0], (float)p[1])).ToArray();
    }
}
