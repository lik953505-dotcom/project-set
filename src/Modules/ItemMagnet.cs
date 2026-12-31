using Godot;


public partial class ItemMagnet : Area2D
{
	// How far away a teammate can be, in pixels.
	[Export] public float MagnetRange = 150.0f;


	// How fast the teammate is pulled in. Lower is slower.
	[Export] public float PullSpeed = 100.0f;


	// Give up when the teammate has not arrived after this many seconds.
	[Export] public float MaxPullTime = 3.0f;


	// Space left between the two robots when the magnet lets go, in pixels.
	[Export] public float StopGap = 2.0f;


	private CharacterBody2D host;
	private CharacterBody2D target;
	private CollisionShape2D targetCollisionShape;
	private AnimatedSprite2D targetAnimatedSprite;


	private bool targetCollisionWasDisabled;
	private bool targetPhysicsWasRunning;
	private float side = 1.0f;
	private float pullTime;


	// Where the magnet has moved the teammate to. Kept here because other
	// scripts, such as network sync, may overwrite the teammate's position.
	private Vector2 pullPosition;
	private string blockedBy = "";


	// After letting go, late position updates can still arrive for a moment.
	// Hold the release spot this long so the teammate does not jump back.
	private const float SettleTime = 0.25f;
	private float settleTimeLeft;


	// True only while the teammate is being pulled in.
	public bool IsMagnetized { get; private set; }


	// The spot right next to the host, on the side the teammate came from.
	private Vector2 StopPosition
	{
		get
		{
			Rect2 body = targetCollisionShape.GlobalTransform * targetCollisionShape.Shape.GetRect();
			return host.GlobalPosition + new Vector2(side * (body.Size.X + StopGap), 0.0f);
		}
	}


	public void Configure(CharacterBody2D host, CharacterBody2D target)
	{
		this.host = host;
		this.target = target;


		targetCollisionShape = target.GetNode<CollisionShape2D>("CollisionShape2D");
		targetAnimatedSprite = target.GetNode<AnimatedSprite2D>("AnimatedSprite2D");


		// Run after other scripts so the magnet has the last word on the position.
		ProcessPhysicsPriority = 1000;
		ProcessPriority = 1000;
	}


	public bool CanAttach()
	{
		if (target == null || target.Visible == false)
		{
			GD.Print("Magnet: the teammate is missing or hidden.");
			return false;
		}


		if (targetCollisionShape.Disabled)
		{
			GD.Print("Magnet: the teammate is already being carried.");
			return false;
		}


		float distance = host.GlobalPosition.DistanceTo(target.GlobalPosition);
		if (distance > MagnetRange)
		{
			GD.Print($"Magnet: too far away. Distance {distance:0}, range {MagnetRange:0}.");
			return false;
		}


		return true;
	}


	private PhysicsShapeQueryParameters2D MakeQuery(Vector2 from)
	{
		// Ignore both bodies, but check for walls and obstacles.
		Transform2D shapeTransform = targetCollisionShape.GlobalTransform;
		shapeTransform.Origin += from - target.GlobalPosition;


		PhysicsShapeQueryParameters2D query = new PhysicsShapeQueryParameters2D();
		query.Shape = targetCollisionShape.Shape;
		query.Transform = shapeTransform;
		query.CollisionMask = target.CollisionMask;
		query.Exclude = new Godot.Collections.Array<Rid> { host.GetRid(), target.GetRid() };
		return query;
	}


	private bool CanMove(Vector2 from, Vector2 to)
	{
		PhysicsShapeQueryParameters2D query = MakeQuery(from);
		query.Motion = to - from;
		float[] travel = GetWorld2D().DirectSpaceState.CastMotion(query);


		// Index 1 is the first hit along the motion vector; 1.0f means unobstructed.
		return travel.Length == 2 && travel[1] == 1.0f;
	}


	// Returns the name of an obstacle at this position, or "" when it is free.
	private string FindObstacle(Vector2 position)
	{
		var hits = GetWorld2D().DirectSpaceState.IntersectShape(MakeQuery(position), 1);
		if (hits.Count == 0)
		{
			return "";
		}


		return hits[0]["collider"].AsGodotObject() is Node node ? node.Name.ToString() : "unknown";
	}


	public void ToggleMagnet()
	{
		if (IsMagnetized)
		{
			// Pressing the key during the pull cancels it.
			Detach();
		}
		else if (CanAttach())
		{
			GD.Print("Magnet: pulling.");
			Attach();
		}
	}


	public void Attach()
	{
		if (IsMagnetized)
		{
			return;
		}


		IsMagnetized = true;
		pullTime = 0.0f;
		settleTimeLeft = 0.0f;
		blockedBy = "";
		pullPosition = target.GlobalPosition;
		side = target.GlobalPosition.X < host.GlobalPosition.X ? -1.0f : 1.0f;


		// Lift the teammate slightly if they are sunk into the floor.
		for (int i = 0; i < 4 && FindObstacle(pullPosition) != ""; i++)
		{
			pullPosition += Vector2.Up;
		}


		targetPhysicsWasRunning = target.IsPhysicsProcessing();
		targetCollisionWasDisabled = targetCollisionShape.Disabled;


		// Stop the teammate from moving on their own while being pulled.
		target.SetPhysicsProcess(false);
		target.Velocity = Vector2.Zero;
		targetCollisionShape.Disabled = true;
		targetAnimatedSprite.Play("idle");
	}


	private void Pull(float delta)
	{
		pullTime += delta;
		if (pullTime > MaxPullTime)
		{
			GD.Print($"Magnet: could not reach you, letting go. Blocked by: {blockedBy}");
			Detach();
			return;
		}


		Vector2 next = pullPosition.MoveToward(StopPosition, PullSpeed * delta);
		Vector2 onlyVertical = new Vector2(pullPosition.X, next.Y);
		Vector2 onlyHorizontal = new Vector2(next.X, pullPosition.Y);


		// Move straight in, or slide along a wall when the straight path is blocked.
		if (CanMove(pullPosition, next))
		{
			pullPosition = next;
		}
		else
		{
			blockedBy = FindObstacle(next);
			if (CanMove(pullPosition, onlyVertical))
			{
				pullPosition = onlyVertical;
			}
			else if (CanMove(pullPosition, onlyHorizontal))
			{
				pullPosition = onlyHorizontal;
			}
		}


		PlaceTarget();


		// Close enough: let go automatically.
		if (pullPosition.DistanceTo(StopPosition) < 1.0f)
		{
			GD.Print("Magnet: arrived, letting go.");
			Detach();
		}
	}


	private void PlaceTarget()
	{
		target.GlobalPosition = pullPosition;
		target.Velocity = Vector2.Zero;
	}


	public void Detach()
	{
		if (IsMagnetized == false)
		{
			return;
		}


		IsMagnetized = false;
		PlaceTarget();


		// Restore prior physics state so remote targets ignore local input.
		targetCollisionShape.Disabled = targetCollisionWasDisabled;
		target.SetPhysicsProcess(targetPhysicsWasRunning);


		// Only a teammate controlled by another computer needs to settle.
		settleTimeLeft = targetPhysicsWasRunning ? 0.0f : SettleTime;
	}


	// Stops early when Q lifts the teammate, which turns their collision off.
	private bool IsSettling()
	{
		return settleTimeLeft > 0.0f && targetCollisionShape.Disabled == false;
	}


	public override void _PhysicsProcess(double delta)
	{
		if (IsMagnetized)
		{
			Pull((float)delta);


			// Online, move the teammate on their own computer too.
			if (target is Player player)
			{
				player.SendMagnetPosition(pullPosition);
			}
		}
		else if (IsSettling())
		{
			settleTimeLeft -= (float)delta;
			PlaceTarget();
		}
	}


	public override void _Process(double delta)
	{
		// Place the teammate again just before drawing, in case sync moved them.
		if (IsMagnetized || IsSettling())
		{
			PlaceTarget();
		}
	}
}