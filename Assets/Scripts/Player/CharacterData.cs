using UnityEngine;

/// <summary>
/// Per-character tuning and presentation. Create via Assets > Create > Sheru Bhai > Character Data
/// and place under Resources/Characters/ so it is found by Character enum name.
/// </summary>
[CreateAssetMenu(menuName = "Sheru Bhai/Character Data", fileName = "CharacterData")]
public class CharacterData : ScriptableObject
{
    public Character character = Character.FRANKLIN;
    public string displayName = "Sheru";
    public GameObject prefab;
    public Sprite portrait;
    public int price;
    public bool unlockedByDefault = true;

    [Header("Stats")]
    public float maxHealth = 100f;
    public float walkSpeed = 2.2f;
    public float runSpeed = 5.5f;
    public float sprintSpeed = 7.5f;
    public float jumpHeight = 1.3f;
    public float punchDamage = 12f;
    public float kickDamage = 18f;

    [Header("Fallback look (procedural body)")]
    public Color bodyColor = new Color(0.9f, 0.55f, 0.2f);
    public Color headColor = new Color(0.85f, 0.65f, 0.5f);

    /// <summary>Loads Resources/Characters/&lt;CHARACTER&gt; or returns built-in defaults.</summary>
    public static CharacterData Load(Character c)
    {
        var data = Resources.Load<CharacterData>("Characters/" + c);
        if (data != null) return data;
        data = CreateInstance<CharacterData>();
        data.character = c;
        data.name = c.ToString();
        switch (c)
        {
            case Character.FRANKLIN:
                data.displayName = "Sheru"; break;
            case Character.GIRL:
                data.displayName = "Rani"; data.bodyColor = new Color(0.85f, 0.2f, 0.45f);
                data.runSpeed = 5.8f; data.punchDamage = 10f; break;
            case Character.AJ:
                data.displayName = "AJ"; data.bodyColor = new Color(0.2f, 0.4f, 0.9f); break;
            case Character.ZOMBIE:
                data.displayName = "Zombie"; data.bodyColor = new Color(0.3f, 0.5f, 0.25f);
                data.headColor = new Color(0.45f, 0.6f, 0.4f); data.maxHealth = 150f;
                data.runSpeed = 4.5f; data.sprintSpeed = 6f; data.punchDamage = 18f; break;
            case Character.SKELETON:
                data.displayName = "Skeleton"; data.bodyColor = new Color(0.9f, 0.9f, 0.85f);
                data.headColor = Color.white; data.maxHealth = 80f; data.sprintSpeed = 8.5f; break;
            case Character.MILITARY:
                data.displayName = "Fauji"; data.bodyColor = new Color(0.3f, 0.35f, 0.2f);
                data.maxHealth = 130f; data.kickDamage = 22f; break;
        }
        return data;
    }
}
