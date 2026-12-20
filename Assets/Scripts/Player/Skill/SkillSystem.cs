using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface ISkill
{
    void ExecuteSkill(PlayerStats playerStats, SkillData data);
    bool CanUse(PlayerStats playerStats, SkillData data);
}
public class SkillFactory
{
    public static ISkill CreateSkill(SkillID skillID)
    {
        switch (skillID)
        {
            
            case SkillID.ShurikenThrow:
                return new ShurikenThrowSkill();
            case SkillID.DamageBoost:
                return new DamageBoost();
            case SkillID.Dash:
                return new DashSkill();
            case SkillID.Slash:
                return new SlashSkill();
            case SkillID.Invincible:
                return new InvincibleSkill(); // Boost stat skills
            case SkillID.HealthBoost:
                return new HealthBoost();
            case SkillID.ManaBoost:
                return new ManaBoost();
            case SkillID.AttackBoost:
                return new DamageBoost();
            case SkillID.DefenseBoost:
                return new DefenseBoost();
            case SkillID.SpeedBoost:
                return new SpeedBoost();
            case SkillID.CritChanceBoost:
                return new CriticalBoost();
            case SkillID.AttackSpeedBoost:
                return new AttackSpeedBoost();

            case SkillID.LifeDrain:
                return new LifeDrainSkill();
            case SkillID.HolySwordFall:
                return new HolySwordFallSkill();
            default:
                throw new ArgumentException("Skill not found for this ID.");
        }
    }
}

[System.Serializable]
public class SkillSaveData
{
    public List<SkillStateData> unlockedSkills = new();
    public List<AssignedSkillData> assignedSkills = new();
}

[System.Serializable]
public class SkillStateData
{
    public SkillID skillID;
    public int level;
}

[System.Serializable]
public class AssignedSkillData
{
    public int slotIndex;
    public SkillID skillID;
}

public class SkillSystem : MonoBehaviour
{
    public List<SkillData> skillList = new();
    public PlayerStats _playerStats;
    private Dictionary<SkillID, float> skillCooldownTimes = new();
    private Dictionary<int, SkillID> assignedSkills = new();
    public event Action<int, SkillID> OnSkillAssigned;
    public event Action<SkillID, int> OnSkillLevelChanged;

    public bool autoCastEnabled = true;
    public PlayerStats PlayerStats => _playerStats ; 
    
    private Dictionary<SkillID, SkillState> unlockedSkills = new();

    private void Start()
    {
        //_playerStats = GetComponent<PlayerStats>();
        StartCoroutine(AutoCastRoutine());
    }
    
    private bool isCasting = false;

    private IEnumerator AutoCastRoutine()
    {
        if (_playerStats.isDead) yield break;
        
        while (true)
        {
            if (autoCastEnabled && !isCasting)
            {
                for (int i = 0; i < 5; i++)
                {
                    if (assignedSkills.ContainsKey(i))
                    {
                        SkillID skillID = assignedSkills[i];
                        if (skillID != SkillID.None && CanUseSkill(skillID))
                        {
                            StartCoroutine(ExecuteSkillWithLock(skillID));
                            break; 
                        }
                    }
                }
            }

            yield return new WaitForSeconds(0.1f); 
        }
    }

    private IEnumerator ExecuteSkillWithLock(SkillID skillID)
    {
        isCasting = true;
        UseSkill(skillID);
        
        yield return new WaitForSeconds(1.5f); 

        isCasting = false;
    }
    
    public SkillSaveData ToData()
    {
        SkillSaveData data = new SkillSaveData();

        // Save unlocked skills
        foreach (var kvp in unlockedSkills)
        {
            data.unlockedSkills.Add(new SkillStateData
            {
                skillID = kvp.Key,
                level = kvp.Value.level
            });
        }

        // Save assigned skills
        foreach (var kvp in assignedSkills)
        {
            data.assignedSkills.Add(new AssignedSkillData
            {
                slotIndex = kvp.Key,
                skillID = kvp.Value
            });
        }

        return data;
    }
    
    public void FromData(SkillSaveData data)
    {
        unlockedSkills.Clear();
        assignedSkills.Clear();
        
        foreach (var state in data.unlockedSkills)
        {
            SkillData skillData = GetSkillData(state.skillID);
            if (skillData != null)
            {
                unlockedSkills[state.skillID] = new SkillState(state.skillID, skillData, state.level);
                _playerStats.SetSkillLevel(state.skillID, state.level);
            }
        }

        // Load assigned skills
        foreach (var assigned in data.assignedSkills)
        {
            assignedSkills[assigned.slotIndex] = assigned.skillID;
            OnSkillAssigned?.Invoke(assigned.slotIndex, assigned.skillID); 
        }
        
        foreach (var kvp in unlockedSkills)
        {
            int level = kvp.Value.level;
            OnSkillLevelChanged?.Invoke(kvp.Key, level);
            
            Debug.Log("level skill " + level);
        }
    }
    
    public void ReapplyPassiveSkills(PlayerStats playerStats)
    {
        foreach (var kvp in unlockedSkills)
        {
            SkillID skillID = kvp.Key;
            SkillState state = kvp.Value;

            SkillData data = GetSkillData(skillID);
            if (data == null) continue;
            
            if (data.skillType == SkillType.Passive)
            {
                ISkill skillInstance = SkillFactory.CreateSkill(skillID);
                skillInstance.ExecuteSkill(playerStats, data);

                Debug.Log($"[SkillSystem] Re-applied passive skill {skillID} (Level {state.level})");
            }
        }
    }

    public bool UnlockSkill(SkillID skillID)
    {
        SkillData data = GetSkillData(skillID);
        if (data == null) return false;

        if (!unlockedSkills.ContainsKey(skillID))
        {
            unlockedSkills[skillID] = new SkillState(skillID, data);
            _playerStats.SetSkillLevel(skillID, 1);
        }
        else
        {
            SkillState state = unlockedSkills[skillID];
            if (state.level >= data.maxLevel) return false;

            state.level++;
            _playerStats.SetSkillLevel(skillID, state.level);
            OnSkillLevelChanged?.Invoke(skillID, state.level);
        }

        ApplyPassiveSkill(skillID);
        return true;
    }
    private void ApplyPassiveSkill(SkillID skillID)
    {
        SkillData data = GetSkillData(skillID);

        if (data == null) return;

        if (data.skillType == SkillType.Passive)
        {
            ISkill skillInstance = SkillFactory.CreateSkill(skillID);
            skillInstance.ExecuteSkill(_playerStats, data);
        }
    }
    public SkillData GetSkillData(SkillID skillID)
    {
        return skillList.Find(s => s.skillID == skillID);
    }

    public void AssignSkillToSlot(int slotIndex, SkillID skillID)
    {
        if (slotIndex < 0 || slotIndex >= 5)
        {
            Debug.Log("Invalid slot.");
            return;
        }

        if (!unlockedSkills.ContainsKey(skillID) && skillID != SkillID.None)
        {
            Debug.Log("Skill is not unlocked.");
            return;
        }

        // Remove the skill from any old slot before assigning it here.
        foreach (var kvp in assignedSkills)
        {
            if (kvp.Value == skillID)
            {
                assignedSkills[kvp.Key] = SkillID.None;
                OnSkillAssigned?.Invoke(kvp.Key, SkillID.None);
                break;
            }
        }

        // Assign the new skill.
        assignedSkills[slotIndex] = skillID;
        OnSkillAssigned?.Invoke(slotIndex, skillID);

        if (skillID != SkillID.None)
            Debug.Log($"Assigned skill {skillID} to slot {slotIndex + 1}");
        else
            Debug.Log($"Cleared skill from slot {slotIndex + 1}");
    }


    public void DecrementSkillPoint()
    {
        if (_playerStats.skillPoints > 0)
        {
            _playerStats.skillPoints--;
            CommonReferent.Instance.playerLevel.skillPoints = _playerStats.skillPoints;
            CommonReferent.Instance.playerLevel.levelSystem.skillPoints = _playerStats.skillPoints;
            
            Debug.Log($"Skill points remaining: {_playerStats.skillPoints}");
        }
        else
        {
            Debug.Log("No skill points remaining.");
        }
    }
    
    public bool CanUnlockSkill(SkillID skillID)
    {
        SkillData data = skillList.Find(s => s.skillID == skillID);
        SkillState state = GetSkillState(skillID);

        int currentLevel = state?.level ?? 0;
        return _playerStats.skillPoints > 0 && currentLevel < data.maxLevel;
    }
    
    private SkillLevelStat GetCurrentLevelStat(SkillID skillID)
    {
        SkillState skillState = GetSkillState(skillID);
        if (skillState == null) return null;

        SkillData skillData = GetSkillData(skillID);
        if (skillData == null) return null;

        return skillData.GetLevelStat(skillState.level);
    }
    

    public bool CanUseSkill(SkillID skillID)
    {
        if (!IsSkillOffCooldown(skillID)) return false;
    
        SkillLevelStat currentLevelStat = GetCurrentLevelStat(skillID);
        if (currentLevelStat == null) return false;
    
        if (_playerStats.currentMana < currentLevelStat.manaCost)
            return false;
    
        SkillData skillData = GetSkillData(skillID);
        ISkill skillInstance = SkillFactory.CreateSkill(skillID);
        
        return skillInstance.CanUse(_playerStats, skillData);
    }
    
    public bool IsSkillOffCooldown(SkillID skillID)
    {
        SkillLevelStat levelStat = GetCurrentLevelStat(skillID);
        if (levelStat == null) return false;
    
        return Time.time >= skillCooldownTimes.GetValueOrDefault(skillID, -Mathf.Infinity) + levelStat.cooldown;
    }

    
    public event Action<SkillID> OnSkillUsed;

    public void UseSkill(SkillID skillID)
    {
        SkillLevelStat currentLevelStat = GetCurrentLevelStat(skillID);
        if (currentLevelStat == null) return;
        
        if (Time.time < skillCooldownTimes.GetValueOrDefault(skillID, -Mathf.Infinity) + currentLevelStat.cooldown)
            return;
        
        if (_playerStats.currentMana < currentLevelStat.manaCost)
        {
            Debug.Log("Not enough Mana.");
            return;
        }

        ISkill skillInstance = SkillFactory.CreateSkill(skillID);
        SkillData skillData = GetSkillData(skillID);
        if (skillInstance.CanUse(_playerStats, skillData))
        {
            _playerStats.UseMana(currentLevelStat.manaCost);
            skillCooldownTimes[skillID] = Time.time;
            skillInstance.ExecuteSkill(_playerStats, skillData);

            OnSkillUsed?.Invoke(skillID);
        }
    }
    
    public int GetSkillLevel(SkillID skillID)
    {
        if (unlockedSkills.TryGetValue(skillID, out SkillState state))
            return state.level;
        return 0;
    }
    
    public int GetFirstAvailableSlot()
    {
        for (int i = 0; i < 5; i++)
        {
            if (!assignedSkills.ContainsKey(i) || assignedSkills[i] == SkillID.None)
            {
                return i; 
            }
        }
        return -1; 
    }

    public bool IsSkillUnlocked(SkillID skillID)
    {
        return unlockedSkills.ContainsKey(skillID);
    }

    public bool IsSkillAssigned(SkillID skillID)
    {
        if (skillID == SkillID.None) return false;

        foreach (var kvp in assignedSkills)
        {
            if (kvp.Value == skillID)
                return true;
        }

        return false;
    }

    /// <summary>
    /// Auto-assigns an unlocked active skill to the first empty slot if it is not already assigned.
    /// </summary>
    public bool TryAutoAssignToEmptySlot(SkillID skillID)
    {
        SkillData data = GetSkillData(skillID);
        if (data == null || data.skillType != SkillType.Active)
            return false;

        if (!IsSkillUnlocked(skillID) || IsSkillAssigned(skillID))
            return false;

        int availableSlot = GetFirstAvailableSlot();
        if (availableSlot == -1)
            return false;

        AssignSkillToSlot(availableSlot, skillID);
        return true;
    }
    
    public SkillID GetAssignedSkill(int index)
    {
        if (index < 0 || index >= 5)
            return SkillID.None;
        return assignedSkills.TryGetValue(index, out SkillID skillID) ? skillID : SkillID.None;
    }


    public SkillState GetSkillState(SkillID skillID)
    {
        if (unlockedSkills.TryGetValue(skillID, out SkillState state))
        {
            return state;
        }
        return null; 
    }
  
    
}
