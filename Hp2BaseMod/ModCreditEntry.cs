using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hp2BaseMod;

/// <summary>
/// Represents a single contributor entry in a mod's credits listing.
/// </summary>
public sealed class ModCreditMember
{
    /// <summary>
    /// The button sprite displayed in the credits list.
    /// </summary>
    public Sprite ButtonSprite { get; }

    /// <summary>
    /// The button sprite displayed when hovered.
    /// </summary>
    public Sprite ButtonOverSprite { get; }

    /// <summary>
    /// The URL opened when the contributor button is clicked.
    /// </summary>
    public string RedirectLink { get; }

    /// <summary>
    /// Creates a new credits member entry.
    /// </summary>
    public ModCreditMember(Sprite buttonSprite, Sprite buttonOverSprite, string redirectLink)
    {
        ButtonSprite = buttonSprite;
        ButtonOverSprite = buttonOverSprite;
        RedirectLink = redirectLink;
    }
}

/// <summary>
/// Represents a mod's credits page entry, consisting of a logo sprite and its contributors.
/// </summary>
public sealed class ModCreditEntry
{
    /// <summary>
    /// The mod logo sprite shown at the top of the credits page.
    /// </summary>
    public Sprite LogoSprite { get; }

    /// <summary>
    /// The contributors listed for this mod.
    /// </summary>
    public IReadOnlyList<ModCreditMember> Members { get; }

    /// <summary>
    /// Creates a new credits entry for a mod.
    /// </summary>
    public ModCreditEntry(Sprite logoSprite, IEnumerable<ModCreditMember> members)
    {
        LogoSprite = logoSprite;
        Members = (members ?? Enumerable.Empty<ModCreditMember>()).ToArray();
    }

    /// <summary>
    /// Creates a new credits entry from tuple definitions.
    /// </summary>
    public ModCreditEntry(
        Sprite logoSprite,
        IEnumerable<(Sprite creditButtonSprite, Sprite creditButtonOverSprite, string redirectLink)> members)
        : this(logoSprite, members?.Select(x => new ModCreditMember(x.creditButtonSprite, x.creditButtonOverSprite, x.redirectLink)))
    {
    }
}
