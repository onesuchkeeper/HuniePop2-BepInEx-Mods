using System.Text;
using Hp2BaseMod;

namespace HuniePopUltimate;

internal static class ExpandedUiDoll
{
    public static void OnPurifyDialogText(UiDoll doll, ref string text)
    {
        PurifyDialogText(ref text);
    }

    public static void PurifyDialogText(ref string __result)
    {
        if (string.IsNullOrWhiteSpace(__result)) return;

        var cleaned = new StringBuilder();
        var write = true;
        var bracketDepth = 0;
        foreach (var character in __result)
        {
            if (bracketDepth > 0)
            {
                cleaned.Append(character);

                if (character == '>')
                {
                    bracketDepth--;
                }
            }
            else if (character == '<')
            {
                cleaned.Append(character);
                bracketDepth++;
            }
            else if (character == '*')
            {
                write = !write;
            }
            else if (write)
            {
                cleaned.Append(character);
            }
        }

        if (!write)
        {
            ModInterface.Log.Warning($"Encountered text with unpaired asterisk: {__result}");
            return;
        }
        else if (bracketDepth != 0)
        {
            ModInterface.Log.Warning($"Encountered unpaired angle brackets: {__result}");
            return;
        }
        else
        {
            __result = cleaned.ToString();
        }
    }
}
