using SM.Domain.Common;

namespace SM.Domain.Entities;

public class Venue
{
    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Type { get; private set; } = string.Empty;
    public string Location { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Venue()
    {
    }

    public Venue(string name, string type, string location, DateTime createdAt)
    {
        SetName(name);
        SetType(type);
        SetLocation(location);
        IsActive = true;
        CreatedAt = createdAt;
    }

    public void Update(string name, string type, string location)
    {
        SetName(name);
        SetType(type);
        SetLocation(location);
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    private void SetName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("场地名称不能为空。");
        }

        Name = name.Trim();
    }

    private void SetType(string type)
    {
        if (string.IsNullOrWhiteSpace(type))
        {
            throw new DomainException("场地类型不能为空。");
        }

        Type = type.Trim();
    }

    private void SetLocation(string location)
    {
        if (string.IsNullOrWhiteSpace(location))
        {
            throw new DomainException("场地位置不能为空。");
        }

        Location = location.Trim();
    }
}
