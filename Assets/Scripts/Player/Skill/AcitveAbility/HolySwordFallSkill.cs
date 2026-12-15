using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Active-skill adapter. SkillSystem owns validation, mana, cooldown, and lifecycle;
/// this instance only locks the target selected during CanUse and resolves the cast.
/// </summary>
public class HolySwordFallSkill : ISkill
{
    private const float EqualDistanceTolerance = 0.05f;
    private EnemyAI lockedTarget;

    public bool CanUse(PlayerStats playerStats, SkillData skillData)
    {
        if (playerStats == null || skillData is not HolySwordFallData data)
            return false;

        int level = playerStats.GetSkillLevel(skillData.skillID);
        SkillLevelStat levelStat = skillData.GetLevelStat(level);
        if (levelStat == null || playerStats.currentMana < levelStat.manaCost)
            return false;

        lockedTarget = SelectTarget(playerStats.transform.position, data.targetSearchRadius);
        return lockedTarget != null;
    }

    public void ExecuteSkill(PlayerStats playerStats, SkillData skillData)
    {
        if (playerStats == null || skillData is not HolySwordFallData data || lockedTarget == null)
            return;

        EnemyAI targetForCast = lockedTarget;
        lockedTarget = null;
        playerStats.StartCoroutine(ResolveCast(playerStats, data, targetForCast));
    }

    private static EnemyAI SelectTarget(Vector2 origin, float radius)
    {
        if (EnemyTracker.Instance == null)
            return null;

        List<EnemyAI> candidates = EnemyTracker.Instance.GetEnemiesInRange(origin, radius);
        float closestSqrDistance = float.MaxValue;
        List<EnemyAI> equallyClose = new();

        foreach (EnemyAI candidate in candidates)
        {
            if (candidate == null || candidate.IsDead || !candidate.gameObject.activeInHierarchy)
                continue;

            float sqrDistance = ((Vector2)candidate.transform.position - origin).sqrMagnitude;
            if (sqrDistance < closestSqrDistance - EqualDistanceTolerance * EqualDistanceTolerance)
            {
                closestSqrDistance = sqrDistance;
                equallyClose.Clear();
                equallyClose.Add(candidate);
            }
            else if (Mathf.Abs(sqrDistance - closestSqrDistance) <= EqualDistanceTolerance * EqualDistanceTolerance)
            {
                equallyClose.Add(candidate);
            }
        }

        return equallyClose.Count == 0 ? null : equallyClose[Random.Range(0, equallyClose.Count)];
    }

    private static IEnumerator ResolveCast(PlayerStats playerStats, HolySwordFallData data, EnemyAI target)
    {
        // The cast is intentionally anchored to this target's position at activation.
        Vector3 impactPosition = target != null ? target.transform.position : playerStats.transform.position;
        GameObject vfxPrefab = data.GetPrefabAtLevel(playerStats.GetSkillLevel(data.skillID));
        if (vfxPrefab != null)
        {
            GameObject vfx = Object.Instantiate(vfxPrefab, impactPosition, Quaternion.identity);
            vfx.transform.localScale *= data.vfxScale;
        }

        playerStats.isUsingSkill = true;
        yield return new WaitForSeconds(data.impactTiming);

        // Never retarget: an invalid/dead locked target simply receives no damage.
        playerStats.GetComponent<PlayerController>()?.ApplySkillDamageToEnemy(target, data.damageMultiplier);
        playerStats.isUsingSkill = false;
    }
}
