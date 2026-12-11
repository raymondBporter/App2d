using App2d.Core.Geometry.Contacts;

namespace App2d.Core.Physics;

public readonly record struct PhysicsContact2D(RigidBody2D First, RigidBody2D Second, CollisionContact2D Geometry);
