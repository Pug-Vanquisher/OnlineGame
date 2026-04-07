using System;
using UnityEngine;

public class PlayerAppearance : MonoBehaviour
{
    public enum AppearanceMaterialType
    {
        Primary,
        Secondary,
        Face
    }

    [Serializable]
    public class MaterialBinding
    {
        public Renderer TargetRenderer;
        public int MaterialSlot = 0;
        public AppearanceMaterialType MaterialType;
    }

    [Header("Material Libraries")]
    [SerializeField] private Material[] primaryMaterials;
    [SerializeField] private Material[] secondaryMaterials;
    [SerializeField] private Material[] faceMaterials;

    [Header("Bindings")]
    [SerializeField] private MaterialBinding[] bindings;

    public int PrimaryCount => primaryMaterials == null ? 0 : primaryMaterials.Length;
    public int SecondaryCount => secondaryMaterials == null ? 0 : secondaryMaterials.Length;
    public int FaceCount => faceMaterials == null ? 0 : faceMaterials.Length;

    public CustomizationData Normalize(CustomizationData source)
    {
        CustomizationData data = source == null
            ? LocalCustomizationStorage.CreateDefault()
            : source.Clone();

        if (string.IsNullOrWhiteSpace(data.Nickname))
            data.Nickname = LocalCustomizationStorage.DefaultNickname;
        else
            data.Nickname = data.Nickname.Trim();

        data.PrimaryIndex = ClampIndex(data.PrimaryIndex, PrimaryCount);
        data.SecondaryIndex = ClampIndex(data.SecondaryIndex, SecondaryCount);
        data.FaceIndex = ClampIndex(data.FaceIndex, FaceCount);

        return data;
    }

    public void ApplyAppearance(CustomizationData source)
    {
        CustomizationData data = Normalize(source);

        for (int i = 0; i < bindings.Length; i++)
        {
            MaterialBinding binding = bindings[i];

            if (binding == null || binding.TargetRenderer == null)
                continue;

            Material materialToApply = GetMaterial(binding.MaterialType, data);
            if (materialToApply == null)
                continue;

            Material[] mats = binding.TargetRenderer.sharedMaterials;
            if (mats == null || mats.Length == 0)
                continue;

            if (binding.MaterialSlot < 0 || binding.MaterialSlot >= mats.Length)
                continue;

            mats[binding.MaterialSlot] = materialToApply;
            binding.TargetRenderer.sharedMaterials = mats;
        }
    }

    private Material GetMaterial(AppearanceMaterialType type, CustomizationData data)
    {
        switch (type)
        {
            case AppearanceMaterialType.Primary:
                return GetMaterialByIndex(primaryMaterials, data.PrimaryIndex);

            case AppearanceMaterialType.Secondary:
                return GetMaterialByIndex(secondaryMaterials, data.SecondaryIndex);

            case AppearanceMaterialType.Face:
                return GetMaterialByIndex(faceMaterials, data.FaceIndex);
        }

        return null;
    }

    private Material GetMaterialByIndex(Material[] library, int index)
    {
        if (library == null || library.Length == 0)
            return null;

        index = ClampIndex(index, library.Length);
        return library[index];
    }

    private int ClampIndex(int index, int count)
    {
        if (count <= 0)
            return 0;

        if (index < 0)
            return 0;

        if (index >= count)
            return count - 1;

        return index;
    }
}