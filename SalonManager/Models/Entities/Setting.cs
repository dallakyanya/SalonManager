namespace SalonManager.Models.Entities;

/// <summary>Настройка салона в виде пары «ключ — значение» (название, часы работы).</summary>
public class Setting
{
    public string Key { get; set; } = "";
    public string Value { get; set; } = "";
}
