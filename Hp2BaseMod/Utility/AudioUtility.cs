using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace Hp2BaseMod.Utility;

/// <summary>
/// Non-blocking and asynchronous helpers for loading external audio clips.
/// </summary>
public static class AudioUtility
{
    private const int RIFF_HEADER_ID = 0x46464952; // "RIFF" little-endian
    private const int WAVE_FORMAT_ID = 0x45564157; // "WAVE" little-endian
    private const int FMT_CHUNK_ID = 0x20746D66;   // "fmt " little-endian
    private const int DATA_CHUNK_ID = 0x61746164;  // "data" little-endian

    private const ushort WAVE_FORMAT_PCM = 1;
    private const ushort WAVE_FORMAT_IEEE_FLOAT = 3;
    private const ushort WAVE_FORMAT_EXTENSIBLE = 0xFFFE;

    /// <summary>
    /// Synchronously decodes a PCM or IEEE-float WAV file from disk into an <see cref="AudioClip"/> without blocking on UnityWebRequest.
    /// </summary>
    /// <param name="path">Path to the WAV file.</param>
    /// <param name="clipName">Optional name for the created clip; defaults to the file name without extension.</param>
    /// <returns>The created <see cref="AudioClip"/>, or null if loading failed.</returns>
    public static AudioClip LoadWav(string path, string clipName = null)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            ModInterface.Log.Error($"Could not find {path} to load {nameof(AudioClip)} from.");
            return null;
        }

        byte[] bytes;
        try
        {
            bytes = File.ReadAllBytes(path);
        }
        catch (Exception ex)
        {
            ModInterface.Log.Error($"Failed to read WAV file '{path}': {ex}");
            return null;
        }

        if (!TryParseWav(bytes, out var samples, out var channels, out var sampleRate, out var error))
        {
            ModInterface.Log.Error($"Failed to parse WAV file '{path}': {error}");
            return null;
        }

        var sampleFrames = samples.Length / channels;
        var name = string.IsNullOrWhiteSpace(clipName) ? Path.GetFileNameWithoutExtension(path) : clipName;
        var clip = AudioClip.Create(name, sampleFrames, channels, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    /// <summary>
    /// Parses a WAV byte buffer (PCM 8/16/24/32-bit or IEEE float 32-bit) into normalized interleaved float samples.
    /// </summary>
    public static bool TryParseWav(byte[] wavBytes, out float[] samples, out int channels, out int sampleRate, out string error)
    {
        samples = null;
        channels = 0;
        sampleRate = 0;
        error = null;

        if (wavBytes == null || wavBytes.Length < 12)
        {
            error = "Buffer is null or too small to be a RIFF WAVE header.";
            return false;
        }

        if (ReadInt32LE(wavBytes, 0) != RIFF_HEADER_ID || ReadInt32LE(wavBytes, 8) != WAVE_FORMAT_ID)
        {
            error = "Missing RIFF/WAVE header.";
            return false;
        }

        var hasFmt = false;
        ushort audioFormat = 0;
        ushort bitsPerSample = 0;
        var dataOffset = -1;
        var dataSize = 0;

        var offset = 12;
        while (offset + 8 <= wavBytes.Length)
        {
            var chunkId = ReadInt32LE(wavBytes, offset);
            var chunkSize = ReadInt32LE(wavBytes, offset + 4);
            offset += 8;

            if (chunkSize < 0 || offset + chunkSize > wavBytes.Length)
            {
                error = "Invalid WAV chunk size.";
                return false;
            }

            if (chunkId == FMT_CHUNK_ID)
            {
                if (chunkSize < 16)
                {
                    error = "WAV fmt chunk is smaller than 16 bytes.";
                    return false;
                }

                audioFormat = ReadUInt16LE(wavBytes, offset);
                channels = ReadUInt16LE(wavBytes, offset + 2);
                sampleRate = ReadInt32LE(wavBytes, offset + 4);
                bitsPerSample = ReadUInt16LE(wavBytes, offset + 14);

                if (audioFormat == WAVE_FORMAT_EXTENSIBLE && chunkSize >= 40)
                {
                    audioFormat = ReadUInt16LE(wavBytes, offset + 24);
                }

                hasFmt = true;
            }
            else if (chunkId == DATA_CHUNK_ID)
            {
                dataOffset = offset;
                dataSize = chunkSize;
                break;
            }

            // Chunks are word-aligned (padded to even byte count).
            offset += chunkSize + (chunkSize & 1);
        }

        if (!hasFmt || dataOffset < 0)
        {
            error = "WAV buffer is missing fmt or data chunk.";
            return false;
        }

        if (channels <= 0 || sampleRate <= 0)
        {
            error = $"Invalid WAV channel count ({channels}) or sample rate ({sampleRate}).";
            return false;
        }

        var bytesPerSample = bitsPerSample / 8;
        if (bytesPerSample <= 0 || (bitsPerSample % 8) != 0)
        {
            error = $"Unsupported bits per sample: {bitsPerSample}.";
            return false;
        }

        var totalSamples = dataSize / bytesPerSample;
        samples = new float[totalSamples];

        if (audioFormat == WAVE_FORMAT_PCM)
        {
            switch (bitsPerSample)
            {
                case 8:
                    for (var i = 0; i < totalSamples; i++)
                    {
                        samples[i] = (wavBytes[dataOffset + i] - 128) / 128f;
                    }
                    return true;

                case 16:
                    for (var i = 0; i < totalSamples; i++)
                    {
                        var sampleOffset = dataOffset + (i * 2);
                        var raw = (short)(wavBytes[sampleOffset] | (wavBytes[sampleOffset + 1] << 8));
                        samples[i] = raw / 32768f;
                    }
                    return true;

                case 24:
                    for (var i = 0; i < totalSamples; i++)
                    {
                        var sampleOffset = dataOffset + (i * 3);
                        var raw = wavBytes[sampleOffset]
                            | (wavBytes[sampleOffset + 1] << 8)
                            | ((sbyte)wavBytes[sampleOffset + 2] << 16);
                        samples[i] = raw / 8388608f;
                    }
                    return true;

                case 32:
                    for (var i = 0; i < totalSamples; i++)
                    {
                        var raw = ReadInt32LE(wavBytes, dataOffset + (i * 4));
                        samples[i] = raw / 2147483648f;
                    }
                    return true;
            }
        }
        else if (audioFormat == WAVE_FORMAT_IEEE_FLOAT && bitsPerSample == 32)
        {
            for (var i = 0; i < totalSamples; i++)
            {
                samples[i] = BitConverter.ToSingle(wavBytes, dataOffset + (i * 4));
            }
            return true;
        }

        error = $"Unsupported WAV format {audioFormat} with {bitsPerSample} bits per sample.";
        samples = null;
        return false;
    }

    /// <summary>
    /// Starts an asynchronous coroutine on <paramref name="host"/> to load an audio file via <see cref="UnityWebRequestMultimedia"/>.
    /// </summary>
    public static Coroutine LoadAudioClipAsync(
        MonoBehaviour host,
        string path,
        AudioType audioType,
        Action<AudioClip> onLoaded,
        Action<string> onError = null)
    {
        if (host == null) throw new ArgumentNullException(nameof(host));
        return host.StartCoroutine(LoadAudioClipRoutine(path, audioType, onLoaded, onError));
    }

    private static IEnumerator LoadAudioClipRoutine(
        string path,
        AudioType audioType,
        Action<AudioClip> onLoaded,
        Action<string> onError)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            var msg = $"Could not find '{path}' to load {nameof(AudioClip)}.";
            ModInterface.Log.Error(msg);
            onError?.Invoke(msg);
            yield break;
        }

        using (var request = UnityWebRequestMultimedia.GetAudioClip("file://" + Path.GetFullPath(path), audioType))
        {
            yield return request.SendWebRequest();

            if (request.isNetworkError || request.isHttpError)
            {
                ModInterface.Log.Error($"Error while loading external {nameof(AudioClip)}: {request.error}");
                onError?.Invoke(request.error);
            }
            else
            {
                onLoaded?.Invoke(DownloadHandlerAudioClip.GetContent(request));
            }
        }
    }

    private static int ReadInt32LE(byte[] buffer, int offset)
        => buffer[offset]
            | (buffer[offset + 1] << 8)
            | (buffer[offset + 2] << 16)
            | (buffer[offset + 3] << 24);

    private static ushort ReadUInt16LE(byte[] buffer, int offset)
        => (ushort)(buffer[offset] | (buffer[offset + 1] << 8));
}
