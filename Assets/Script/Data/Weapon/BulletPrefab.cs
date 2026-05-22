// BulletPrefab.cs
using UnityEngine;

[CreateAssetMenu(fileName = "BulletPrefab", menuName = "Weapons/Bullet Prefab")]
public class BulletPrefab : ScriptableObject
{
    [Tooltip("The prefab GameObject that has ProjectileBullet (or any BulletBase) on its root.")]
    public GameObject bulletPrefab;
}