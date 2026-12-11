
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ZyramonStatsView : MonoBehaviour
{
    // SOLID - SRP:
    // Chỉ hiển thị bảng chỉ số Zyramon.

    // OOP - Encapsulation:
    // UI references chỉ được cấu hình trong Inspector.

    [Header("Element Backgrounds")]
    [SerializeField] private Sprite waterBackground;
    [SerializeField] private Sprite fireBackground;
    [SerializeField] private Sprite grassBackground;

    [Header("UI")]
    [SerializeField] private Image typeBackground;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private Image healthFill;

    [Header("Optional Party Icon")]
    [SerializeField] private Image monsterIcon;

    public void Bind(ZyramonBattleData data)
    {
        if (data == null)
        {
            gameObject.SetActive(false);
            return;
        }

        gameObject.SetActive(true);

        // Lấy Sprite nền theo hệ.
        typeBackground.sprite = GetElementBackground(
            data.element
        );

        nameText.text = data.monsterName;
        levelText.text = $"Lv. {data.level}";

        // Fill HP hiển thị theo tỷ lệ 0..1.
        healthFill.type = Image.Type.Filled;
        healthFill.fillMethod = Image.FillMethod.Horizontal;
        healthFill.fillOrigin = 0;
        healthFill.fillAmount = data.HealthRatio;

        if (monsterIcon != null)
        {
            monsterIcon.sprite = data.iconSprite;
            monsterIcon.enabled = data.iconSprite != null;
        }
    }

    private Sprite GetElementBackground(
        ZyramonElement element)
    {
        // Có thể thêm hệ mới bằng cách mở rộng hàm.
        switch (element)
        {
            case ZyramonElement.Water:
                return waterBackground;

            case ZyramonElement.Fire:
                return fireBackground;

            case ZyramonElement.Grass:
                return grassBackground;

            default:
                return grassBackground;
        }
    }
}
