using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Gravemarch.Core.Editor
{
    public sealed class GMAudioImporter : AssetPostprocessor
    {
        const string Root = "Assets/Gravemarch/Audio/Clips/";
        public override uint GetVersion() => 1;

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Root, StringComparison.Ordinal)) return;
            var importer = (AudioImporter)assetImporter;
            bool bed = assetPath.StartsWith(Root + "Ambience/", StringComparison.Ordinal);
            bool music = assetPath.StartsWith(Root + "Music/", StringComparison.Ordinal);
            // Combat and chest recordings also serve hero-relative positional cues.
            importer.forceToMono = !bed && !music && !assetPath.StartsWith(Root + "Story/", StringComparison.Ordinal) &&
                !assetPath.StartsWith(Root + "SpellLayers/", StringComparison.Ordinal);
            float seconds = Duration(assetPath);
            var settings = importer.defaultSampleSettings;
            settings.loadType = music || (bed && seconds >= 7f) || seconds >= 20f
                ? AudioClipLoadType.Streaming
                : seconds <= 4f ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.CompressedInMemory;
            settings.compressionFormat = settings.loadType == AudioClipLoadType.DecompressOnLoad
                ? AudioCompressionFormat.PCM : AudioCompressionFormat.Vorbis;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            settings.quality = 0.66f;
            settings.preloadAudioData = settings.loadType != AudioClipLoadType.Streaming;
            importer.defaultSampleSettings = settings;
        }

        // WAV duration is available before the AudioClip itself has been imported.
        static float Duration(string file)
        {
            using var stream = File.OpenRead(file);
            using var reader = new BinaryReader(stream, Encoding.ASCII);
            stream.Position = 12;
            uint bytesPerSecond = 0;
            while (stream.Position + 8 <= stream.Length)
            {
                uint tag = reader.ReadUInt32(), size = reader.ReadUInt32();
                long start = stream.Position;
                if (tag == 0x20746D66 && size >= 16)  // fmt
                {
                    stream.Position += 8;
                    bytesPerSecond = reader.ReadUInt32();
                }
                if (tag == 0x61746164 && bytesPerSecond != 0) return (float)size / bytesPerSecond;  // data
                stream.Position = start + size + (size & 1);
            }
            throw new InvalidDataException("Missing WAV format or data chunk in " + file);
        }
    }
}
