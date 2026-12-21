using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace DataLoader.Cutscenes;

public sealed class DialogWordToken
{
    public string LeadingWhitespace { get; set; } = string.Empty;
    public int LeadingPauses { get; set; }
    public string PostPauseWhitespace { get; set; } = string.Empty;
    public string WordText { get; set; } = string.Empty;
    public int GapStartCharIndex { get; set; }
    public int StartCharIndex { get; set; }
    public int EndCharIndex => StartCharIndex + (WordText?.Length ?? 0);
}

/// <summary>
/// Pure helper methods for <see cref="DialogLine"/> inline pause syntax (<c>▸</c>),
/// duration calculation, text purification, and expression timeline sorting/evaluation.
/// Matches <c>UiDoll.ReadDialogLine</c> / <c>UiDoll.Update</c> behavior.
/// </summary>
public static class DialogLineHelper
{
    public const char PauseChar = '\u25B8'; // ▸
    public const string TrailingPauses = "▸▸▸▸▸";
    public const int TrailingPauseCount = 5;
    public const float UnvoicedSecondsPerChar = 0.05f;
    public const float MinDialogDuration = 0.25f;

    public static string PurifyDialogText(string rawText)
    {
        if (string.IsNullOrEmpty(rawText)) return string.Empty;
        return rawText.Replace("▸", string.Empty);
    }

    public static int GetTotalEffectiveLength(string rawText)
        => (rawText?.Length ?? 0) + TrailingPauseCount;

    public static float CalculateDuration(string rawText, AudioClip audioClip)
        => CalculateDuration(rawText, ReferenceEquals(audioClip, null) ? (float?)null : audioClip.length);

    public static float CalculateDuration(string rawText, float? audioClipLength = null)
    {
        if (audioClipLength.HasValue)
        {
            return Math.Max(audioClipLength.Value, MinDialogDuration);
        }

        var totalLen = GetTotalEffectiveLength(rawText);
        return Math.Max(totalLen * UnvoicedSecondsPerChar, MinDialogDuration);
    }

    public static int ComputePauseCountForSeconds(float seconds, string currentRawText, AudioClip audioClip)
        => ComputePauseCountForSeconds(seconds, currentRawText, ReferenceEquals(audioClip, null) ? (float?)null : audioClip.length);

    public static int ComputePauseCountForSeconds(float seconds, string currentRawText, float? audioClipLength = null)
    {
        if (seconds <= 0f) return 0;

        if (!audioClipLength.HasValue || audioClipLength.Value <= 0f)
        {
            return Math.Max(1, (int)Math.Round(seconds / UnvoicedSecondsPerChar));
        }

        var totalLen = Math.Max(1, GetTotalEffectiveLength(currentRawText));
        // When voiced: duration = audioClip.length, each char takes audioClip.length / (totalLen + k).
        // Solving k / (totalLen + k) * audioClip.length = seconds => k = seconds * totalLen / max(0.001f, audioClip.length - seconds)
        var denom = Math.Max(0.001f, audioClipLength.Value - seconds);
        return Math.Max(1, (int)Math.Round(seconds * totalLen / denom));
    }

    public static string InsertPausesAt(string rawText, int caretIndex, int count)
    {
        rawText ??= string.Empty;
        if (count <= 0) return rawText;
        var idx = Math.Max(0, Math.Min(caretIndex, rawText.Length));
        return rawText.Insert(idx, new string(PauseChar, count));
    }

    public static int GetCharIndexAtPercent(string rawText, float percentRead)
    {
        var totalLen = GetTotalEffectiveLength(rawText);
        if (totalLen <= 0) return 0;
        var p = Math.Max(0f, Math.Min(1f, percentRead));
        var idx = (int)Math.Floor(totalLen * p);
        return Math.Max(0, Math.Min(idx, totalLen - 1));
    }

    public static string GetRevealedPurifiedTextAtPercent(string rawText, float percentRead)
    {
        rawText ??= string.Empty;
        var effective = rawText + TrailingPauses;
        var p = Math.Max(0f, Math.Min(1f, percentRead));
        var count = Math.Max(0, Math.Min((int)Math.Floor(effective.Length * p), effective.Length));
        return PurifyDialogText(effective.Substring(0, count));
    }

    /// <summary>
    /// Returns the active character in <c>rawText + TrailingPauses</c> matching <c>UiDoll.Update</c>
    /// so pauses (<c>▸</c>), spaces, and punctuation close the mouth to neutral.
    /// </summary>
    public static char? GetMouthCharAtPercent(string rawText, float percentRead)
    {
        var effective = (rawText ?? string.Empty) + TrailingPauses;
        var p = Math.Max(0f, Math.Min(1f, percentRead));
        var count = Math.Max(0, Math.Min((int)Math.Floor(effective.Length * p), effective.Length));
        if (count <= 0) return null;
        return effective[count - 1];
    }

    public static void SortExpressions(DialogLine line)
    {
        if (line?.expressions == null) return;
        line.expressions.Sort((a, b) =>
        {
            if (a == null && b == null) return 0;
            if (a == null) return -1;
            if (b == null) return 1;
            return a.percentRead.CompareTo(b.percentRead);
        });
    }

    public static DialogLineExpression EvaluateExpressionAtPercent(DialogLine line, float percentRead)
    {
        if (line == null) return null;
        if (percentRead >= 1f && line.endExpression != null)
        {
            return line.endExpression;
        }

        DialogLineExpression active = line.startExpression;
        if (line.expressions != null)
        {
            foreach (var exp in line.expressions)
            {
                if (exp != null && percentRead >= exp.percentRead)
                {
                    active = exp;
                }
            }
        }

        return active;
    }

    public static List<DialogWordToken> TokenizeWords(string rawText, out string trailingSuffix)
    {
        var tokens = new List<DialogWordToken>();
        rawText ??= string.Empty;

        int i = 0;
        int n = rawText.Length;

        while (i < n)
        {
            var wsStart = i;
            while (i < n && char.IsWhiteSpace(rawText[i])) i++;
            var ws = rawText.Substring(wsStart, i - wsStart);

            int pauses = 0;
            while (i < n && rawText[i] == PauseChar)
            {
                pauses++;
                i++;
            }

            // Capture any whitespace mixed after pauses before the word
            var wsAfterPausesStart = i;
            while (i < n && char.IsWhiteSpace(rawText[i])) i++;
            var postWs = i > wsAfterPausesStart ? rawText.Substring(wsAfterPausesStart, i - wsAfterPausesStart) : string.Empty;

            if (i >= n)
            {
                var sbTail = new StringBuilder();
                sbTail.Append(ws);
                sbTail.Append(PauseChar, pauses);
                sbTail.Append(postWs);
                trailingSuffix = sbTail.ToString();
                return tokens;
            }

            int wordStart = i;
            while (i < n && !char.IsWhiteSpace(rawText[i]) && rawText[i] != PauseChar)
            {
                i++;
            }

            tokens.Add(new DialogWordToken
            {
                LeadingWhitespace = ws,
                LeadingPauses = pauses,
                PostPauseWhitespace = postWs,
                WordText = rawText.Substring(wordStart, i - wordStart),
                GapStartCharIndex = wsStart,
                StartCharIndex = wordStart
            });
        }

        trailingSuffix = string.Empty;
        return tokens;
    }

    public static string ReconstructFromTokens(IReadOnlyList<DialogWordToken> tokens, string trailingSuffix)
    {
        var sb = new StringBuilder();
        if (tokens != null)
        {
            for (int i = 0; i < tokens.Count; i++)
            {
                var t = tokens[i];
                sb.Append(t.LeadingWhitespace);
                if (t.LeadingPauses > 0)
                {
                    sb.Append(PauseChar, t.LeadingPauses);
                }
                sb.Append(t.PostPauseWhitespace);
                sb.Append(t.WordText);
            }
        }
        sb.Append(trailingSuffix ?? string.Empty);
        return sb.ToString();
    }

    public static int ComputeLeadingPausesForPercent(
        IReadOnlyList<DialogWordToken> tokens,
        string trailingSuffix,
        int wordIndex,
        float targetPercent)
    {
        if (tokens == null || wordIndex < 0 || wordIndex >= tokens.Count) return 0;

        int prefixBeforePauses = 0;
        for (int i = 0; i < wordIndex; i++)
        {
            prefixBeforePauses += tokens[i].LeadingWhitespace.Length
                + tokens[i].LeadingPauses
                + tokens[i].PostPauseWhitespace.Length
                + tokens[i].WordText.Length;
        }
        prefixBeforePauses += tokens[wordIndex].LeadingWhitespace.Length;

        int totalWithoutThisPause = TrailingPauseCount + (trailingSuffix?.Length ?? 0);
        for (int i = 0; i < tokens.Count; i++)
        {
            totalWithoutThisPause += tokens[i].LeadingWhitespace.Length
                + tokens[i].PostPauseWhitespace.Length
                + tokens[i].WordText.Length;
            if (i != wordIndex)
            {
                totalWithoutThisPause += tokens[i].LeadingPauses;
            }
        }

        var clamped = Math.Max(0f, Math.Min(0.95f, targetPercent));
        var desired = (clamped * totalWithoutThisPause - prefixBeforePauses) / Math.Max(0.05f, 1f - clamped);
        return Math.Max(0, Math.Min(250, (int)Math.Round(desired)));
    }

    /// <summary>
    /// Computes the closest integer number of <c>▸</c> spacers for token <paramref name="tokenIndex"/>
    /// so that its gap occupies <paramref name="desiredGapFraction"/> of the full dialog timeline.
    /// </summary>
    public static int ComputePausesForGapFraction(
        IReadOnlyList<DialogWordToken> tokens,
        string trailingSuffix,
        int tokenIndex,
        float desiredGapFraction)
    {
        if (tokens == null || tokenIndex < 0 || tokenIndex >= tokens.Count) return 0;

        var target = tokens[tokenIndex];
        int nonPauseWs = target.LeadingWhitespace.Length + target.PostPauseWhitespace.Length;

        int otherCharsWithWs = TrailingPauseCount + (trailingSuffix?.Length ?? 0);
        for (int i = 0; i < tokens.Count; i++)
        {
            otherCharsWithWs += tokens[i].LeadingWhitespace.Length
                + tokens[i].PostPauseWhitespace.Length
                + tokens[i].WordText.Length;
            if (i != tokenIndex)
            {
                otherCharsWithWs += tokens[i].LeadingPauses;
            }
        }

        var clamped = Math.Max(0f, Math.Min(0.90f, desiredGapFraction));
        var desiredPauses = (clamped * otherCharsWithWs - nonPauseWs) / Math.Max(0.10f, 1f - clamped);
        return Math.Max(0, Math.Min(250, (int)Math.Round(desiredPauses)));
    }
}
