namespace PocketEmpire.Entities;

public abstract class Entity
{
    public string Id { get; }
    public int Q { get; set; }
    public int R { get; set; }
    public int Hp { get; set; }
    public int MaxHp { get; set; }

    protected Entity(string id, int q, int r, int hp, int maxHp)
    {
        Id = id;
        Q = q;
        R = r;
        Hp = hp;
        MaxHp = maxHp;
    }

    public void Move(int dq, int dr)
    {
        Q += dq;
        R += dr;
    }

    public virtual void Update() { }

    public bool IsAlive => Hp > 0;

    public void TakeDamage(int damage)
    {
        Hp = Math.Max(0, Hp - damage);
    }

    public void RestoreHp(int amount)
    {
        Hp = Math.Min(MaxHp, Hp + amount);
    }
}
