using Robust.Shared.Physics;

namespace Content.Shared._Floof.Ropes.Systems;

/// <summary>
///     Removes <see cref="CollisionWakeComponent"/> from entities with <see cref="NoCollisionWakeComponent"/>.
///     Removal is deferred to the next tick to avoid conflicts with physics processing.
/// </summary>
public sealed class NoCollisionWakeSystem : EntitySystem
{
    private readonly Queue<EntityUid> _queue = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<NoCollisionWakeComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<NoCollisionWakeComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<NoCollisionWakeComponent, PhysicsSleepEvent>(OnSleep);
        SubscribeLocalEvent<CollisionWakeComponent, ComponentStartup>(OnCollisionWakeStartup);
    }

    private void OnMapInit(Entity<NoCollisionWakeComponent> ent, ref MapInitEvent args)
    {
        QueueRemoval(ent);
    }

    private void OnStartup(Entity<NoCollisionWakeComponent> ent, ref ComponentStartup args)
    {
        QueueRemoval(ent);
    }

    private void OnSleep(Entity<NoCollisionWakeComponent> ent, ref PhysicsSleepEvent args)
    {
        QueueRemoval(ent);
    }

    private void OnCollisionWakeStartup(Entity<CollisionWakeComponent> ent, ref ComponentStartup args)
    {
        QueueRemoval(ent);
    }

    private void QueueRemoval(EntityUid uid)
    {
        if (HasComp<CollisionWakeComponent>(uid) && HasComp<NoCollisionWakeComponent>(uid))
            _queue.Enqueue(uid);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        while (_queue.TryDequeue(out var uid))
        {
            if (HasComp<CollisionWakeComponent>(uid))
                RemComp<CollisionWakeComponent>(uid);
        }
    }
}
