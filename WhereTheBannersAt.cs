using System;
using System.Collections.Generic;
using System.Linq;
using ExileCore;
using ExileCore.PoEMemory.Components;
using ExileCore.PoEMemory.MemoryObjects;
using ExileCore.Shared.Enums;
using ExileCore.Shared.Helpers;
using SharpDX;
using Vector2 = System.Numerics.Vector2;
using Vector3 = System.Numerics.Vector3;

namespace WhereTheBannersAt;

public class WhereTheBannersAt : BaseSettingsPlugin<WhereTheBannersAtSettings>
{
    private enum BannerType { Defiance, Dread, War }

    private record struct BannerData(Entity Entity, BannerType Type, Vector3 WorldPos, Vector2 GridPos, float Radius);

    private record struct BannerSkillInfo(int BaseRadius, int MoreAoePctPerValour);

    private readonly Dictionary<uint, BannerData> _banners = new();
    private List<BannerData> _renderBanners = new();
    // Cached skill stats per banner type
    private readonly Dictionary<BannerType, BannerSkillInfo> _skillInfo = new();

    // Banner buff name -> banner type mapping for reading valour charges
    private static readonly Dictionary<string, BannerType> BannerBuffNames = new()
    {
        { "armour_evasion_banner_buff_aura", BannerType.Defiance },
        { "puresteel_banner_buff_aura", BannerType.Dread },
        // War banner TBD
    };

    // Skill name -> banner type mapping
    private static readonly Dictionary<string, BannerType> SkillNames = new(StringComparer.OrdinalIgnoreCase)
    {
        { "DefianceBanner", BannerType.Defiance },
        { "DreadBanner", BannerType.Dread },
        { "WarBanner", BannerType.War },
    };

    public WhereTheBannersAt()
    {
        Name = "Where The Banners At";
    }

    public override bool Initialise() => true;

    public override void EntityAdded(Entity entity)
    {
        TryTrackBanner(entity);
    }

    private static BannerType? ClassifyBanner(string metadata)
    {
        return metadata switch
        {
            not null when metadata.Contains("ArmourEvasionBannerGround", StringComparison.Ordinal) => BannerType.Defiance,
            not null when metadata.Contains("DreadBannerGround", StringComparison.Ordinal) => BannerType.Dread,
            not null when metadata.Contains("WarBannerGround", StringComparison.Ordinal)
                      || metadata.Contains("AccuracyBannerGround", StringComparison.Ordinal) => BannerType.War,
            _ => null
        };
    }

    private void TryTrackBanner(Entity entity)
    {
        if (_banners.ContainsKey(entity.Id)) return;

        var metadata = entity.Metadata;
        if (metadata == null) return;

        var type = ClassifyBanner(metadata);
        if (type == null) return;

        _banners[entity.Id] = new BannerData(entity, type.Value, entity.PosNum, entity.PosNum.WorldToGrid(), 0);
    }

    public override void EntityRemoved(Entity entity)
    {
        _banners.Remove(entity.Id);
    }

    public override void AreaChange(AreaInstance area)
    {
        _banners.Clear();
        _renderBanners.Clear();
        _skillInfo.Clear();
    }

    private void UpdateSkillInfo()
    {
        var actor = GameController.Player?.GetComponent<Actor>();
        if (actor?.ActorSkills == null) return;

        foreach (var skill in actor.ActorSkills)
        {
            if (skill.Name == null || !SkillNames.TryGetValue(skill.Name, out var bannerType))
                continue;

            var stats = skill.Stats;
            if (stats == null) continue;

            stats.TryGetValue(GameStat.ActiveSkillAreaOfEffectRadius, out var baseRadius);
            stats.TryGetValue(GameStat.BannerAreaOfEffectPctFinalPerResource, out var morePerValour);

            _skillInfo[bannerType] = new BannerSkillInfo(baseRadius, morePerValour);
        }
    }

    private int GetValourFromBanner(Entity bannerEntity, BannerType type)
    {
        var buffs = bannerEntity.GetComponent<Buffs>()?.BuffsList;
        if (buffs == null) return 0;

        foreach (var buff in buffs)
        {
            if (buff?.Name != null && BannerBuffNames.TryGetValue(buff.Name, out var buffType) && buffType == type)
                return buff.BuffCharges;

            // Fallback: banner_debuff_aura has charges matching valour on all banner types
            if (buff?.Name == "banner_debuff_aura")
                return buff.BuffCharges;
        }

        return 0;
    }

    private float ComputeRadius(BannerType type, Entity bannerEntity)
    {
        if (!_skillInfo.TryGetValue(type, out var info) || info.BaseRadius <= 0)
        {
            // Fallback to settings slider
            return type switch
            {
                BannerType.Defiance => (float)Settings.Defiance.Radius.Value,
                BannerType.Dread => (float)Settings.Dread.Radius.Value,
                BannerType.War => (float)Settings.War.Radius.Value,
                _ => 46f
            };
        }

        var valour = GetValourFromBanner(bannerEntity, type);

        // "X% more Area of Effect per Valour" is a "more" multiplier on area
        // Area multiplier = (1 + valour * pctPerValour / 100)
        // Radius = baseRadius * sqrt(areaMultiplier) since area scales with radius^2
        var areaMultiplier = 1f + valour * info.MoreAoePctPerValour / 100f;
        var radius = info.BaseRadius * MathF.Sqrt(areaMultiplier);

        return radius;
    }

    private void GetBannerSettings(BannerType type, out bool enable, out bool drawWorld, out bool drawMap, out Color color, out int thickness, out int segments)
    {
        switch (type)
        {
            case BannerType.Defiance:
                enable = Settings.Defiance.Enable; drawWorld = Settings.Defiance.DrawWorld; drawMap = Settings.Defiance.DrawMap;
                color = Settings.Defiance.Color.Value; thickness = Settings.Defiance.Thickness; segments = Settings.Defiance.Segments;
                break;
            case BannerType.Dread:
                enable = Settings.Dread.Enable; drawWorld = Settings.Dread.DrawWorld; drawMap = Settings.Dread.DrawMap;
                color = Settings.Dread.Color.Value; thickness = Settings.Dread.Thickness; segments = Settings.Dread.Segments;
                break;
            case BannerType.War:
                enable = Settings.War.Enable; drawWorld = Settings.War.DrawWorld; drawMap = Settings.War.DrawMap;
                color = Settings.War.Color.Value; thickness = Settings.War.Thickness; segments = Settings.War.Segments;
                break;
            default:
                enable = false; drawWorld = false; drawMap = false;
                color = Color.White; thickness = 3; segments = 24;
                break;
        }
    }

    public override Job Tick()
    {
        // Update skill info from player's Actor component
        UpdateSkillInfo();

        // Scan all entities for banners (catches pre-existing entities missed by EntityAdded)
        foreach (var entity in GameController.Entities)
        {
            if (entity == null) continue;
            TryTrackBanner(entity);
        }

        var toRemove = new List<uint>();
        var updated = new List<BannerData>(_banners.Count);

        foreach (var (id, data) in _banners)
        {
            if (!data.Entity.IsValid)
            {
                toRemove.Add(id);
                continue;
            }

            var radius = ComputeRadius(data.Type, data.Entity);
            updated.Add(data with
            {
                WorldPos = data.Entity.PosNum,
                GridPos = data.Entity.PosNum.WorldToGrid(),
                Radius = radius
            });
        }

        foreach (var id in toRemove)
            _banners.Remove(id);

        _renderBanners = updated;
        return null;
    }

    public override void Render()
    {
        if (!Settings.Enable.Value || !GameController.InGame)
            return;

        if (_renderBanners.Count == 0)
            return;

        var ingameUi = GameController.Game.IngameState.IngameUi;

        if (Settings.DisableDrawOnLeftOrRightPanelsOpen &&
            (ingameUi.OpenLeftPanel.IsVisible || ingameUi.OpenRightPanel.IsVisible))
            return;

        if (!Settings.IgnoreFullscreenPanels && ingameUi.FullscreenPanels.Any(x => x.IsVisible))
            return;

        if (!Settings.IgnoreLargePanels && ingameUi.LargePanels.Any(x => x.IsVisible))
            return;

        var largeMapVisible = ingameUi.Map.LargeMap.IsVisible;

        foreach (var banner in _renderBanners)
        {
            GetBannerSettings(banner.Type, out var enable, out var drawWorld, out var drawMap, out var color, out var thickness, out var segments);

            if (!enable)
                continue;

            var radius = banner.Radius;

            if (drawWorld)
            {
                Graphics.DrawCircleInWorld(banner.WorldPos, radius * 10f, color, thickness, segments, false);
            }

            if (drawMap && largeMapVisible)
            {
                Graphics.DrawCircleOnLargeMap(banner.GridPos, false, radius, color, thickness, segments);
            }
        }
    }
}
