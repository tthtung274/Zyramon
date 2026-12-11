using UnityEngine;

[DefaultExecutionOrder(-1000)]
[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public sealed class SpriteAbilityClickSound : SpriteTapSoundBase
{
    // Attach to Ability_01, Ability_02, Ability_03; each can use its own clip.
    // Does not execute combat logic: BattleWorldController remains responsible.
}
