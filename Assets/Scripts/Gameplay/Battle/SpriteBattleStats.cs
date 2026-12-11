
using UnityEngine;
using TMPro;

public class SpriteBattleStats : MonoBehaviour
{
    // SOLID - SRP:
    // Class chỉ hiển thị thông tin chỉ số Zyramon.

    // OOP - Encapsulation:
    // Dữ liệu UI được giữ private và cấu hình Inspector.

    [Header("Type Background")]
    [SerializeField] private SpriteRenderer typeBackground;

    [SerializeField] private Sprite waterSprite;
    [SerializeField] private Sprite fireSprite;
    [SerializeField] private Sprite grassSprite;

    [Header("Text")]
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text levelText;

    [Header("Health")]
    [SerializeField] private SpriteRenderer healthFill;

    private Vector3 fillOriginalScale;
    private Vector3 fillOriginalPosition;

    private void Awake()
    {
        fillOriginalScale = healthFill.transform.localScale;
        fillOriginalPosition = healthFill.transform.localPosition;
    }

    public void SetData(ZyramonBattleData data)
    {
        if (data == null)
        {
            gameObject.SetActive(false);
            return;
        }

        gameObject.SetActive(true);

        nameText.text = data.monsterName;
        levelText.text = $"Lv. {data.level}";

        typeBackground.sprite =
            GetTypeSprite(data.element);

        SetHealth(data.currentHP, data.maxHP);
    }

    public void SetHealth(int currentHP, int maxHP)
    {
        float ratio = Mathf.Clamp01(
            (float)currentHP / Mathf.Max(1, maxHP)
        );

        // Thu nhỏ sprite Fill theo trục X.
        // Bù vị trí để mép trái thanh máu không đổi.
        Vector3 scale = fillOriginalScale;
        scale.x *= ratio;
        healthFill.transform.localScale = scale;

        float fullWidth =
            healthFill.sprite.bounds.size.x *
            fillOriginalScale.x;

        Vector3 position = fillOriginalPosition;
        position.x -= fullWidth * (1f - ratio) * 0.5f;

        healthFill.transform.localPosition = position;
    }

    private Sprite GetTypeSprite(ZyramonElement element)
    {
        switch (element)
        {
            case ZyramonElement.Water:
                return waterSprite;

            case ZyramonElement.Fire:
                return fireSprite;

            case ZyramonElement.Grass:
                return grassSprite;

            default:
                return grassSprite;
        }
    }
}
