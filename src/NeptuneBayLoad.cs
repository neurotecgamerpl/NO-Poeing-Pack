using System.Linq;
using UnityEngine;

namespace PoeingPack;

public sealed class NeptuneBayLoad : MonoBehaviour
{
    public WeaponManager manager;

    public BayDoor[] doors;

    public Weapon[] rounds;

    private void Update()
    {
        WeaponStation currentWeaponStation = manager.currentWeaponStation;
        if (currentWeaponStation == null || currentWeaponStation.Ammo == 0)
        {
            return;
        }
        for (int i = 0; i < rounds.Length; i++)
        {
            if (!rounds[i] || rounds[i].ammo <= 0 || !currentWeaponStation.Weapons.Contains(rounds[i]))
            {
                continue;
            }
            BayDoor[] array = doors;
            foreach (BayDoor bayDoor in array)
            {
                if ((bool)bayDoor)
                {
                    bayDoor.OpenDoor(0.75f);
                }
            }
            break;
        }
    }

    internal static void ShowHydra(Weapon round)
    {
        MeshRenderer[] componentsInChildren = round.GetComponentsInChildren<MeshRenderer>(includeInactive: true);
        if (!componentsInChildren.Any((MeshRenderer r) => r.name == "TorpedoMain"))
        {
            return;
        }
        MeshRenderer[] array = componentsInChildren;
        foreach (MeshRenderer meshRenderer in array)
        {
            if (IsHydraMesh(meshRenderer.name) && meshRenderer.GetComponentInParent<Weapon>() == round)
            {
                MeshFilter component = meshRenderer.GetComponent<MeshFilter>();
                if ((bool)component && (bool)component.sharedMesh)
                {
                    GameObject obj = new GameObject("P-5 mounted " + meshRenderer.name);
                    obj.layer = meshRenderer.gameObject.layer;
                    obj.transform.SetParent(meshRenderer.transform, worldPositionStays: false);
                    obj.transform.SetParent(round.transform, worldPositionStays: true);
                    obj.AddComponent<MeshFilter>().sharedMesh = component.sharedMesh;
                    MeshRenderer meshRenderer2 = obj.AddComponent<MeshRenderer>();
                    meshRenderer2.sharedMaterials = meshRenderer.sharedMaterials;
                    NeptuneMountedMesh neptuneMountedMesh = obj.AddComponent<NeptuneMountedMesh>();
                    neptuneMountedMesh.round = round;
                    neptuneMountedMesh.original = meshRenderer;
                    neptuneMountedMesh.visible = meshRenderer2;
                    meshRenderer2.enabled = !meshRenderer.enabled || !meshRenderer.gameObject.activeInHierarchy;
                }
            }
        }
    }

    private static bool IsHydraMesh(string name)
    {
        switch (name)
        {
            case "RotorWing1":
            case "RotorWing2":
            case "WingL":
            case "WingR":
            case "KozuchTorpedos":
            case "ParachuteBox":
            case "TorpedoMain":
                return true;
            default:
                return false;
        }
    }
}
