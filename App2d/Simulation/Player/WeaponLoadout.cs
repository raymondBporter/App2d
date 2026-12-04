namespace App2d.Simulation;

public enum HeroWeapon { None, Sword, Spear, Pistol }
public enum WeaponHand { Left, Right }

public readonly record struct WeaponLoadout(HeroWeapon Left, HeroWeapon Right)
{
    public static WeaponLoadout Starting => new(HeroWeapon.Sword, HeroWeapon.Pistol);

    public HeroWeapon this[WeaponHand hand] => hand switch
    {
        WeaponHand.Left => Left,
        WeaponHand.Right => Right,
        _ => throw new ArgumentOutOfRangeException(nameof(hand))
    };

    public bool Contains(HeroWeapon weapon) => Left == weapon || Right == weapon;
}
