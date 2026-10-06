using System;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace AslRecognition
{
    /// <summary>Wire format v1 shared with ASLServer~/asl_server/protocol.py.</summary>
    public static class AslProtocol
    {
        public const int Version = 1;

        /// <summary>Maps a server stdout line to a startup stage. Prefixes match main() in server.py.</summary>
        public static ServerStartupStage ParseStartupLine(string line)
        {
            if (string.IsNullOrEmpty(line)) return ServerStartupStage.None;
            if (line.StartsWith("ASL_SERVER_READY port=", StringComparison.Ordinal)) return ServerStartupStage.Ready;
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
                        (int?)obj["sequence_length"] ?? 30));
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
                (float?)obj["latency_ms"] ?? 0f);
        }

        private static Vector2[] ParsePoints(JToken points) =>
            points.Select(p => new Vector2((float)p[0], (float)p[1])).ToArray();
    }
}
