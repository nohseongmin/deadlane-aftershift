using UnityEngine;

// The same root owns the artwork and colliders. Custom ground queries use Standing too.
public sealed class ImpactBody {
    const float MinimumImpactKmh = 22f;
    const float EnergyScale = .018f;
    readonly float durability;
    public readonly Transform Root;
    public float Health { get; private set; }
    public bool Standing => Health > 0f;

    public ImpactBody(Transform parent, string name, float durability) {
        Root = new GameObject(name).transform;
        Root.SetParent(parent, false);
        this.durability = Health = durability;
    }

    public void Restore() {
        Health = durability;
        Root.gameObject.SetActive(true);
    }

    public bool Strike(DriveMotor motor, Vector3 outwardNormal) {
        float closing = -Vector3.Dot(motor.PlanarVelocity, outwardNormal) * 3.6f;
        if (!Standing || closing < MinimumImpactKmh) return false;
        float massFactor = motor.MaxHealth / 100f;
        Health = Mathf.Max(0, Health - EnergyScale * closing * closing * massFactor);
        if (Standing) return false;
        Break();
        return true;
    }

    public void Break() {
        Health = 0f;
        Root.gameObject.SetActive(false);
    }
}

