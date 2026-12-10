using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// Assets/Data/Tables의 CSV를 읽어 게임이 쓰는 ScriptableObject에 쓴다. 게임은 실행 중에 CSV를 읽지 않는다.
// 모든 표를 먼저 읽고 검사해서, 하나라도 틀리면 아무것도 쓰지 않는다. 반쯤 바뀐 수치로 게임이 도는 일을 막는다.
// 저장할 때 자동으로 바꾸지 않고 메뉴를 누르게 했다. 고치던 중인 표가 바로 반영되지 않는다.
public static class TableImporter
{
    private const string TableFolder = "Assets/Data/Tables";
    private const string UnitFolder = "Assets/Data/Units";
    private const string SkillFolder = "Assets/Data/Skills";
    private const string UpgradeTablePath = "Assets/Data/UpgradeTable.asset";
    private const string StageTablePath = "Assets/Data/StageTable.asset";
    private const string PlayerId = "Unit_Player";

    // 표로 관리하는 유닛. 여기 없는 유닛(Battle 씬의 Unit_Melee, Unit_Ranged, Unit_Tank)은 표에 적어도 거부한다.
    private static readonly string[] UnitIds = { PlayerId, "Enemy_Melee", "Enemy_Ranged", "Enemy_Tank", "Enemy_Fast", "Enemy_Elite" };

    // 플레이어 스킬. 강화 표 에셋(UpgradeTable)의 스킬과 같은 순서다. 적 AI의 스킬은 표로 관리하지 않아 여기 없다.
    private static readonly string[] SkillIds = { "Skill_FrostNova", "Skill_Lightning", "Skill_Meteor" };

    // 스테이지 표의 종류별 비율 열과 그 적. 스테이지 표 에셋(StageTable)의 적과 같은 순서다.
    private static readonly string[] EnemyColumns = { "melee", "ranged", "tank", "fast", "elite" };
    private static readonly string[] EnemyIds = { "Enemy_Melee", "Enemy_Ranged", "Enemy_Tank", "Enemy_Fast", "Enemy_Elite" };

    [MenuItem("Tools/Data/Import Tables")]
    public static void ImportAll()
    {
        var errors = new List<string>();
        Table units = Table.Read($"{TableFolder}/units.csv", errors,
            "id", "max_hp", "move_speed", "attack_damage", "attack_range", "experience");
        Table attack = Table.Read($"{TableFolder}/attack_levels.csv", errors, "level", "damage", "interval", "orbs", "player_level");
        Table skills = Table.Read($"{TableFolder}/skill_levels.csv", errors, "skill", "level", "damage", "radius", "cooldown", "player_level");
        Table vitality = Table.Read($"{TableFolder}/vitality_levels.csv", errors, "level", "max_hp_bonus", "regen");
        Table speed = Table.Read($"{TableFolder}/speed_levels.csv", errors, "level", "move_speed_bonus");
        Table cooldown = Table.Read($"{TableFolder}/cooldown_levels.csv", errors, "level", "cooldown_reduction");

        Table stages = Table.Read($"{TableFolder}/stages.csv", errors,
            "stage", "seconds", "start_rate", "end_rate", "melee", "ranged", "tank", "fast", "elite", "hp_scale", "damage_scale");

        var writes = new List<Write>();
        ReadUnits(units, writes, errors);
        ReadUpgrades(attack, skills, vitality, speed, cooldown, writes, errors);
        ReadStages(stages, writes, errors);

        if (errors.Count > 0)
        {
            Debug.LogError($"표를 읽지 못해 아무것도 바꾸지 않았다 ({errors.Count}개)\n{string.Join("\n", errors)}");
            return;
        }

        var changes = new List<string>();
        foreach (Write write in writes) write.Apply(changes);
        foreach (Write write in writes) AssetDatabase.SaveAssetIfDirty(write.Asset);
        Debug.Log(changes.Count == 0 ? "표를 읽었다. 바뀐 값이 없다" : $"표를 읽었다. 바뀐 값 {changes.Count}개\n{string.Join("\n", changes)}");
    }

    private static void ReadUnits(Table table, List<Write> writes, List<string> errors)
    {
        foreach (Row row in table.RowsById("id", UnitIds))
        {
            string path = $"{UnitFolder}/{row.Text("id")}.asset";
            var unit = AssetDatabase.LoadAssetAtPath<UnitDefinition>(path);
            if (unit == null)
            {
                errors.Add($"{row.Where}: {path}가 없다");
                continue;
            }

            string id = row.Text("id");
            writes.Add(Write.Property(unit, "MaxHp", row.Positive("max_hp"), $"{id} max_hp"));
            writes.Add(Write.Property(unit, "MoveSpeed", row.Positive("move_speed"), $"{id} move_speed"));
            writes.Add(Write.Property(unit, "AttackRange", row.Positive("attack_range"), $"{id} attack_range"));
            writes.Add(Write.Property(unit, "Experience", row.IntAtLeast("experience", 0f), $"{id} experience"));

            // 플레이어의 공격력은 attack_levels.csv의 1레벨이 정한다. 같은 값을 두 표에 적지 않게 여기서는 비워 둔다.
            if (id != PlayerId)
                writes.Add(Write.Property(unit, "AttackDamage", row.ZeroOrMore("attack_damage"), $"{id} attack_damage"));
            else if (row.Text("attack_damage").Length > 0)
                errors.Add($"{row.Where}: {PlayerId}의 'attack_damage' 칸은 비워 둔다 (attack_levels.csv의 1레벨이 정한다)");
        }
    }

    // 강화 표 세 장을 UpgradeTable 하나에 쓴다. 1레벨 값은 강화하기 전의 값이므로 플레이어와 스킬 에셋에도 쓴다.
    private static void ReadUpgrades(Table attackTable, Table skillTable, Table vitalityTable, Table speedTable, Table cooldownTable, List<Write> writes, List<string> errors)
    {
        var target = AssetDatabase.LoadAssetAtPath<UpgradeTable>(UpgradeTablePath);
        var player = AssetDatabase.LoadAssetAtPath<UnitDefinition>($"{UnitFolder}/{PlayerId}.asset");
        if (target == null || player == null)
        {
            errors.Add($"{UpgradeTablePath} 또는 {PlayerId} 에셋이 없다");
            return;
        }

        List<Row> attack = attackTable.Levels("level");
        writes.Add(Write.Path(target, "attack.Array.size", attack.Count, "기본 공격 레벨 수"));
        float orbs = 1f; // 게임은 구슬을 늘리기만 하므로, 앞 레벨보다 적게 적은 값은 거부한다
        for (int i = 0; i < attack.Count; i++)
        {
            float damage = attack[i].ZeroOrMore("damage");
            float interval = attack[i].Positive("interval");
            orbs = attack[i].IntAtLeast("orbs", orbs);
            writes.Add(Write.Path(target, $"attack.Array.data[{i}].orbs", orbs, $"기본 공격 {i + 1}레벨 orbs"));
            writes.Add(Write.Path(target, $"attack.Array.data[{i}].damage", damage, $"기본 공격 {i + 1}레벨 damage"));
            writes.Add(Write.Path(target, $"attack.Array.data[{i}].interval", interval, $"기본 공격 {i + 1}레벨 interval"));
            writes.Add(Write.Path(target, $"attack.Array.data[{i}].playerLevel", attack[i].IntAtLeast("player_level", 1f), $"기본 공격 {i + 1}레벨 player_level"));
            if (i > 0) continue;
            writes.Add(Write.Property(player, "AttackDamage", damage, $"{PlayerId} 공격력"));
            writes.Add(Write.Property(player, "AttackDuration", interval, $"{PlayerId} 공격 간격"));
        }

        skillTable.CheckKnown("skill", SkillIds);
        var serialized = new SerializedObject(target);
        for (int s = 0; s < SkillIds.Length; s++)
        {
            string id = SkillIds[s];
            var skill = AssetDatabase.LoadAssetAtPath<SkillDefinition>($"{SkillFolder}/{id}.asset");
            SerializedProperty slot = serialized.FindProperty($"skills.Array.data[{s}].skill");
            if (skill == null || slot == null || slot.objectReferenceValue != skill)
            {
                errors.Add($"{UpgradeTablePath}의 {s + 1}번째 스킬이 {id}가 아니다");
                continue;
            }

            List<Row> levels = skillTable.Levels("level", "skill", id);
            writes.Add(Write.Path(target, $"skills.Array.data[{s}].levels.Array.size", levels.Count, $"{id} 레벨 수"));
            for (int i = 0; i < levels.Count; i++)
            {
                float damage = levels[i].ZeroOrMore("damage");
                float radius = levels[i].Positive("radius");
                float cooldown = levels[i].AtLeast("cooldown", SkillDefinition.MinCooldown);
                string path = $"skills.Array.data[{s}].levels.Array.data[{i}]";
                writes.Add(Write.Path(target, $"{path}.damage", damage, $"{id} {i + 1}레벨 damage"));
                writes.Add(Write.Path(target, $"{path}.radius", radius, $"{id} {i + 1}레벨 radius"));
                writes.Add(Write.Path(target, $"{path}.cooldown", cooldown, $"{id} {i + 1}레벨 cooldown"));
                writes.Add(Write.Path(target, $"{path}.playerLevel", levels[i].IntAtLeast("player_level", 1f), $"{id} {i + 1}레벨 player_level"));
                if (i > 0) continue;
                writes.Add(Write.Property(skill, "Amount", damage, $"{id} 기본 피해"));
                writes.Add(Write.Property(skill, "Radius", radius, $"{id} 기본 반경"));
                writes.Add(Write.Property(skill, "Cooldown", cooldown, $"{id} 기본 쿨다운"));
            }
        }

        List<Row> vitality = vitalityTable.Levels("level");
        writes.Add(Write.Path(target, "vitality.Array.size", vitality.Count, "생명력 레벨 수"));
        for (int i = 0; i < vitality.Count; i++)
        {
            writes.Add(Write.Path(target, $"vitality.Array.data[{i}].maxHpBonus", vitality[i].ZeroOrMore("max_hp_bonus"), $"생명력 {i + 1}레벨 max_hp_bonus"));
            writes.Add(Write.Path(target, $"vitality.Array.data[{i}].regen", vitality[i].ZeroOrMore("regen"), $"생명력 {i + 1}레벨 regen"));
        }

        List<Row> speed = speedTable.Levels("level");
        writes.Add(Write.Path(target, "speed.Array.size", speed.Count, "이동 속도 레벨 수"));
        for (int i = 0; i < speed.Count; i++)
            writes.Add(Write.Path(target, $"speed.Array.data[{i}].bonus", speed[i].ZeroOrMore("move_speed_bonus"), $"이동 속도 {i + 1}레벨 move_speed_bonus"));

        List<Row> cooldownRows = cooldownTable.Levels("level");
        writes.Add(Write.Path(target, "cooldown.Array.size", cooldownRows.Count, "쿨다운 감소 레벨 수"));
        for (int i = 0; i < cooldownRows.Count; i++)
        {
            float reduction = cooldownRows[i].ZeroOrMore("cooldown_reduction");
            if (reduction >= 1f) errors.Add($"{cooldownRows[i].Where}: 'cooldown_reduction' 칸은 1보다 작아야 한다 ({reduction})");
            writes.Add(Write.Path(target, $"cooldown.Array.data[{i}].reduction", reduction, $"쿨다운 감소 {i + 1}레벨 cooldown_reduction"));
        }
    }

    private static void ReadStages(Table table, List<Write> writes, List<string> errors)
    {
        var target = AssetDatabase.LoadAssetAtPath<StageTable>(StageTablePath);
        if (target == null)
        {
            errors.Add($"{StageTablePath}가 없다");
            return;
        }

        var serialized = new SerializedObject(target);
        for (int i = 0; i < EnemyIds.Length; i++)
        {
            SerializedProperty slot = serialized.FindProperty($"enemies.Array.data[{i}]");
            if (slot == null || slot.objectReferenceValue == null || slot.objectReferenceValue.name != EnemyIds[i])
                errors.Add($"{StageTablePath}의 {i + 1}번째 적이 {EnemyIds[i]}가 아니다");
        }

        List<Row> rows = table.Levels("stage");
        writes.Add(Write.Path(target, "stages.Array.size", rows.Count, "스테이지 수"));
        for (int i = 0; i < rows.Count; i++)
        {
            Row row = rows[i];
            string path = $"stages.Array.data[{i}]";
            string label = $"{i + 1}스테이지";
            writes.Add(Write.Path(target, $"{path}.seconds", row.Positive("seconds"), $"{label} seconds"));
            writes.Add(Write.Path(target, $"{path}.startRate", row.ZeroOrMore("start_rate"), $"{label} start_rate"));
            writes.Add(Write.Path(target, $"{path}.endRate", row.ZeroOrMore("end_rate"), $"{label} end_rate"));
            writes.Add(Write.Path(target, $"{path}.hpScale", row.Positive("hp_scale"), $"{label} hp_scale"));
            writes.Add(Write.Path(target, $"{path}.damageScale", row.ZeroOrMore("damage_scale"), $"{label} damage_scale"));

            float total = 0f;
            writes.Add(Write.Path(target, $"{path}.weights.Array.size", EnemyColumns.Length, $"{label} 적 종류 수"));
            for (int t = 0; t < EnemyColumns.Length; t++)
            {
                float weight = row.ZeroOrMore(EnemyColumns[t]);
                total += weight;
                writes.Add(Write.Path(target, $"{path}.weights.Array.data[{t}]", weight, $"{label} {EnemyColumns[t]}"));
            }
            if (total == 0f) errors.Add($"{row.Where}: 적 종류의 비율이 모두 0이다");
        }
    }

    // 에셋의 값 하나를 바꾸는 일. 검사가 모두 끝난 뒤에 한꺼번에 적용한다. 배열은 크기를 먼저 바꾸고 칸을 채운다.
    private readonly struct Write
    {
        public readonly Object Asset;
        private readonly string path;
        private readonly float value;
        private readonly string label; // 바뀐 값을 알릴 때의 이름

        private Write(Object asset, string path, float value, string label)
        {
            Asset = asset;
            this.path = path;
            this.value = value;
            this.label = label;
        }

        public static Write Path(Object asset, string path, float value, string label) => new Write(asset, path, value, label);

        // 데이터의 값은 코드에서 읽기만 하게 막아 두어(private set), 직렬화된 이름(자동 속성의 뒷받침 필드)으로 쓴다.
        public static Write Property(Object asset, string property, float value, string label) =>
            new Write(asset, $"<{property}>k__BackingField", value, label);

        public void Apply(List<string> changes)
        {
            var serialized = new SerializedObject(Asset);
            SerializedProperty target = serialized.FindProperty(path);
            bool whole = target.propertyType != SerializedPropertyType.Float; // 정수와 배열 크기
            float before = whole ? target.intValue : target.floatValue;
            if (before == value) return;

            if (whole) target.intValue = (int)value;
            else target.floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            changes.Add($"{label}: {before} → {value}");
        }
    }

    // CSV 한 장. 첫 줄이 열 이름이다. 값에 쉼표나 따옴표를 쓰지 않는 표만 다룬다.
    private class Table
    {
        private readonly string name;
        private readonly List<Row> rows = new List<Row>();
        private readonly List<string> errors;
        private bool readable; // 파일이 있고 열이 맞는가. 아니면 줄을 보지 않는다

        private Table(string name, List<string> errors)
        {
            this.name = name;
            this.errors = errors;
        }

        public static Table Read(string path, List<string> errors, params string[] columns)
        {
            var table = new Table(Path.GetFileName(path), errors);
            if (!File.Exists(path))
            {
                errors.Add($"{path}가 없다");
                return table;
            }

            List<string> lines = ReadLines(path);
            string[] header = lines.Count > 0 ? Split(lines[0]) : new string[0];
            int errorsBefore = errors.Count;
            foreach (string column in columns)
                if (System.Array.IndexOf(header, column) < 0) errors.Add($"{table.name}: '{column}' 열이 없다");
            foreach (string column in header)
                if (System.Array.IndexOf(columns, column) < 0) errors.Add($"{table.name}: 모르는 열 '{column}'");
            if (header.Length != columns.Length) errors.Add($"{table.name}: 열이 {columns.Length}개여야 하는데 {header.Length}개다");
            if (errors.Count > errorsBefore) return table; // 열이 틀리면 값을 읽어도 뜻이 없다
            table.readable = true;

            for (int i = 1; i < lines.Count; i++)
            {
                string[] cells = Split(lines[i]);
                if (System.Array.TrueForAll(cells, cell => cell.Length == 0)) continue; // 엑셀이 남긴 빈 줄
                string where = $"{table.name} {i + 1}번째 줄";
                if (cells.Length != header.Length)
                {
                    errors.Add($"{where}: 값이 {header.Length}개여야 하는데 {cells.Length}개다");
                    continue;
                }
                table.rows.Add(new Row(where, header, cells, errors));
            }
            return table;
        }

        // 정해진 이름이 한 번씩만 나와야 하는 표. 빠진 것, 겹친 것, 모르는 이름을 모두 알린다.
        public IEnumerable<Row> RowsById(string column, string[] ids)
        {
            var found = new List<string>();
            var valid = new List<Row>();
            if (!readable) return valid;
            foreach (Row row in rows)
            {
                string id = row.Text(column);
                if (System.Array.IndexOf(ids, id) < 0) errors.Add($"{row.Where}: 표로 관리하지 않는 이름 '{id}'");
                else if (found.Contains(id)) errors.Add($"{row.Where}: '{id}' 줄이 두 번 나온다");
                else
                {
                    found.Add(id);
                    valid.Add(row);
                }
            }
            foreach (string id in ids)
                if (!found.Contains(id)) errors.Add($"{name}: '{id}' 줄이 없다");
            return valid;
        }

        // 번호가 1부터 차례로 이어져야 하는 표 (레벨, 스테이지). 이름 열을 주면 그 이름의 줄만 본다.
        public List<Row> Levels(string numberColumn, string idColumn = null, string id = null)
        {
            var levels = new List<Row>();
            if (!readable) return levels;
            foreach (Row row in rows)
            {
                if (idColumn != null && row.Text(idColumn) != id) continue;
                levels.Add(row);
                if (row.Text(numberColumn) != levels.Count.ToString())
                    errors.Add($"{row.Where}: '{numberColumn}' 칸에 {levels.Count}을 적어야 하는데 '{row.Text(numberColumn)}'이다 (1부터 차례로 적는다)");
            }
            if (levels.Count == 0) errors.Add(id == null ? $"{name}: 줄이 하나도 없다" : $"{name}: '{id}' 줄이 하나도 없다");
            return levels;
        }

        public void CheckKnown(string column, string[] ids)
        {
            foreach (Row row in rows)
                if (System.Array.IndexOf(ids, row.Text(column)) < 0) errors.Add($"{row.Where}: 표로 관리하지 않는 이름 '{row.Text(column)}'");
        }

        // 엑셀에서 열어 둔 파일도 읽을 수 있게 공유 모드로 연다.
        private static List<string> ReadLines(string path)
        {
            var lines = new List<string>();
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var reader = new StreamReader(stream, Encoding.UTF8))
                while (reader.ReadLine() is string line) lines.Add(line);
            return lines;
        }

        private static string[] Split(string line)
        {
            string[] cells = line.Split(',');
            for (int i = 0; i < cells.Length; i++) cells[i] = cells[i].Trim();
            return cells;
        }
    }

    private class Row
    {
        public readonly string Where; // 오류에 적을 자리. 예: "units.csv 3번째 줄"
        private readonly string[] header;
        private readonly string[] cells;
        private readonly List<string> errors;

        public Row(string where, string[] header, string[] cells, List<string> errors)
        {
            Where = where;
            this.header = header;
            this.cells = cells;
            this.errors = errors;
        }

        public string Text(string column) => cells[System.Array.IndexOf(header, column)];

        public float Positive(string column)
        {
            float value = Number(column);
            if (value <= 0f) errors.Add($"{Where}: '{column}' 칸은 0보다 커야 한다 ({Text(column)})");
            return value;
        }

        public float ZeroOrMore(string column) => AtLeast(column, 0f);

        public float AtLeast(string column, float min)
        {
            float value = Number(column);
            if (value < min) errors.Add($"{Where}: '{column}' 칸은 {min} 이상이어야 한다 ({Text(column)})");
            return value;
        }

        public float IntAtLeast(string column, float min)
        {
            float value = AtLeast(column, min);
            if (value >= min && value != Mathf.Floor(value)) errors.Add($"{Where}: '{column}' 칸은 정수여야 한다 ({Text(column)})");
            return value;
        }

        // 컴퓨터의 언어 설정과 상관없이 소수점을 '.'으로 읽는다. 숫자가 아니면 알리고, 범위 오류가 겹쳐 나오지 않게 NaN을 돌려준다.
        private float Number(string column)
        {
            if (float.TryParse(Text(column), NumberStyles.Float, CultureInfo.InvariantCulture, out float value)
                && !float.IsNaN(value) && !float.IsInfinity(value)) return value;
            errors.Add($"{Where}: '{column}' 칸이 숫자가 아니다 ({Text(column)})");
            return float.NaN;
        }
    }
}
