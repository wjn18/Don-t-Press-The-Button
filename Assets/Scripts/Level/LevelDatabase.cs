using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// 全部关卡的索引表，控制关卡顺序。
/// </summary>
[CreateAssetMenu(fileName = "LevelDatabase", menuName = "DontPressButton/Level Database")]
public class LevelDatabase : ScriptableObject
{
    public List<LevelDefinition> levels = new List<LevelDefinition>();

    public IEnumerable<LevelDefinition> OrderedLevels =>
        levels.Where(level => level != null).OrderBy(level => level.sortOrder);

    public LevelDefinition FindById(string levelId) =>
        levels.Find(level => level != null && level.levelId == levelId);
}
