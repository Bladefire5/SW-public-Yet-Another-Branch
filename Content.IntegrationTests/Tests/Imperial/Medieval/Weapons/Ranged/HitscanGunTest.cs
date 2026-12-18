using System.Numerics;
using Content.Server.Weapons.Ranged.Systems;
using Content.Shared.Damage;
using Content.Shared.Weapons.Ranged;
using Content.Shared.Weapons.Ranged.Components;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using Robust.Shared.Prototypes;
using Robust.UnitTesting;

namespace Content.IntegrationTests.Tests.Imperial.Medieval.Weapons.Ranged;

[TestFixture]
public sealed class HitscanGunTest : RobustIntegrationTest
{
    private const string Prototypes = """
        - type: entity
          id: TestMedievalHitscanGun
          components:
          - type: Gun
            minAngle: 0
            maxAngle: 0
            soundGunshot: null

        - type: entity
          id: TestMedievalHitscanReflector
          components:
          - type: Damageable
            damageContainer: Biological
          - type: Physics
            bodyType: Static
          - type: Fixtures
            fixtures:
              target:
                shape: !type:PhysShapeCircle
                  radius: 0.35
                mask:
                - MobMask
                layer:
                - MobLayer
          - type: Reflect
            reflectProb: 1
            spread: 0
            soundOnReflect: null

        - type: hitscan
          id: TestMedievalUnreflectableHitscan
          reflective: None
          damage:
            types:
              Piercing: 10

        - type: hitscan
          id: TestMedievalReflectableHitscan
          reflective: Energy
          damage:
            types:
              Piercing: 10
        """;

    [TestCase("TestMedievalUnreflectableHitscan", 10f)]
    [TestCase("TestMedievalReflectableHitscan", 0f)]
    public async Task GunDamagesOnlyTheTerminalHit(string hitscanId, float expectedDamage)
    {
        var options = new ServerIntegrationOptions
        {
            Pool = false,
            ContentStart = true,
            LoadTestAssembly = false,
            ExtraPrototypes = Prototypes,
            ContentAssemblies = [typeof(Content.Server.Entry.EntryPoint).Assembly, typeof(Content.Shared.Entry.EntryPoint).Assembly],
            Options = new() { LoadConfigAndUserData = false },
        };
        foreach (var (cvar, value) in PoolManager.TestCvars)
            options.CVarOverrides[cvar] = value;

        using var server = StartServer(options);
        await server.WaitIdleAsync();
        var entities = server.EntMan;

        await server.WaitAssertion(() =>
        {
            var maps = server.System<SharedMapSystem>();
            maps.CreateMap(out var mapId);
            var grid = server.MapMan.CreateGridEntity(mapId);
            var plating = new Tile(server.ResolveDependency<ITileDefinitionManager>()["Plating"].TileId);
            for (var x = 0; x < 5; x++)
                maps.SetTile(grid.Owner, grid.Comp, new Vector2i(x, 0), plating);

            var origin = new EntityCoordinates(grid.Owner, 0.5f, 0.5f);
            var targetPoint = origin.Offset(new Vector2(4f, 0f));
            var gun = entities.SpawnEntity("TestMedievalHitscanGun", origin);
            var target = entities.SpawnEntity("TestMedievalHitscanReflector", targetPoint);
            var hitscan = server.ProtoMan.Index(new ProtoId<HitscanPrototype>(hitscanId));

            server.System<GunSystem>().Shoot(gun, entities.GetComponent<GunComponent>(gun), [(null, hitscan)],
                origin, targetPoint, out _);

            Assert.That(entities.GetComponent<DamageableComponent>(target).TotalDamage.Float(), Is.EqualTo(expectedDamage));
        });
    }
}
