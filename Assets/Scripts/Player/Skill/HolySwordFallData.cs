using Sirenix.OdinInspector;
using UnityEngine;

[CreateAssetMenu(fileName = "Holy Sword Fall", menuName = "Skill System/Holy Sword Fall Data")]
public class HolySwordFallData : SkillData
{
    [Title("Holy Sword Fall")]
    [MinValue(0f)] public float targetSearchRadius = 6f;
    [MinValue(0f)] public float damageMultiplier = 1.5f;
    [MinValue(0.01f)] public float vfxScale = 1f;
    [MinValue(0f)] public float impactTiming = 0.18f;
}
