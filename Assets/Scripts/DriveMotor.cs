using System;
using UnityEngine;

public enum VehicleKind { Sedan, Bike, Van }

public readonly struct VehicleStats
{
    public readonly string Name;
    public readonly float MaxHealth, TopSpeedKmh, Acceleration, Handling;

    public VehicleStats(string name, float health, float speed, float acceleration, float handling)
    {
        Name = name;
        MaxHealth = health;
        TopSpeedKmh = speed;
        Acceleration = acceleration;
        Handling = handling;
    }
}

[DisallowMultipleComponent]
public sealed class DriveMotor : MonoBehaviour
{
    private const float KmhPerMps = 3.6f;
    private const float ReverseTopKmh = 21f;
    private const float IdleRpm = 800f;
    private const float ShiftRpm = 5100f;
    private const float UpshiftSeconds = .38f;
    private const float DownshiftSeconds = .25f;
    private const float Gravity = 20f;
    private const float RoadGrip = 13f;
    private const float SlideGrip = 3.6f;
    private const float LiftOffDeceleration = 1.05f;
    private const float TireAcceleration = 30f;
    private const float SlidingAcceleration = 15f;
    private const float DriftAngle = 31f;
    private const float CrestMinSpeed = 12f;
    private const float CrestLookahead = .18f;
    private const float SuspensionTravel = .18f;
    private const float GradeResponse = 10f;
    // Limits suspension rebound on steep mesa faces to about four metres above the takeoff point.
    private const float MaxLaunchRise = 12.8f;
    private const float SlopeLoad = 3.6f;
    private const float BoostDrainPerSecond = 25f;
    private const float MaxStep = .02f;
    private const float CurbHeight = .16f;
    // The steepest triangulated mesa shoulder has a grade of 1.64.
    private const float MaxRoadGrade = 1.8f;
    private static readonly float[] UpshiftKmh = { 32f, 58f, 87f, 120f, 158f, 224f };
    private static readonly float[] WheelPull = { 4.65f, 3.75f, 3.15f, 2.6f, 2.2f, 1.9f };
    private static readonly VehicleStats[] Vehicles = {
        new VehicleStats("Sedan", 100f, 112f, 4.65f, 1f),
        new VehicleStats("Motorbike", 72f, 134f, 6.25f, 1.22f),
        new VehicleStats("Van", 155f, 98f, 3.75f, .84f)
    };
    public VehicleKind Kind { get; private set; }
    public VehicleStats Spec => Stats(Kind);
    public static VehicleStats Stats(VehicleKind kind)
    {
        if ((uint)kind >= (uint)Vehicles.Length) throw new ArgumentOutOfRangeException(nameof(kind));
        return Vehicles[(int)kind];
    }
    public void SetVehicle(VehicleKind kind)
    {
        Stats(kind);
        Kind = kind;
    }
    public float MaxHealth => Spec.MaxHealth;
    private bool externalInput;
    public bool ExternalInput
    {
        get => externalInput;
        set { externalInput = value; if (value) ReleaseCursor(); }
    }
    public Vector3 PlanarVelocity { get; private set; }
    public float SpeedKmh => PlanarVelocity.magnitude * KmhPerMps;
    public float TopSpeedKmh => Spec.TopSpeedKmh + 13f * EngineRank;
    public float BoostTopKmh => TopSpeedKmh + 28f + 3f * EngineRank;
    public bool Grounded { get; private set; }
    public bool HandbrakeHeld { get; private set; }
    public float AirHeight => Mathf.Max(0f, transform.position.y - supportY);
    public Func<Vector3, float, float, float> SurfaceHeight { get; set; }
    public float DriftAmount { get; private set; }
    public float Nitro { get; private set; }
    public float EngineRpm { get; private set; }
    public float Throttle => Mathf.Abs(pedal);
    public bool Boosting { get; private set; }
    public float BoostDrainMultiplier { get; set; } = 1f;
    public bool Shifting => shiftRemaining > 0f;
    public int Gear => reversing ? -1 : SpeedKmh < .7f && Throttle < .03f ? 0 : gearIndex + 1;
    public int EngineRank
    {
        get => engineRank;
        set => engineRank = Mathf.Clamp(value, 0, 5);
    }

    private int engineRank, gearIndex, nextGear;
    private float pedal, steer, handbrake, boostBlend, yawSpeed, grip;
    private float shiftRemaining, shiftLength, shiftStartRpm;
    private float flatGroundY, supportY, verticalSpeed, heading, groundProjection;
    private bool reversing, nitroEmpty, capturedCursor;

    private void Awake() => Respawn(transform.position, transform.rotation);

    private void Update()
    {
        if (ExternalInput || !Application.isFocused || capturedCursor) return;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        capturedCursor = true;
    }

    private void OnDisable() => ReleaseCursor();
    private void OnApplicationFocus(bool focused) { if (!focused) ReleaseCursor(); }
    private void ReleaseCursor()
    {
        if (!capturedCursor) return;
        capturedCursor = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void FixedUpdate()
    {
        if (ExternalInput) return;
        float gas = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
        float turn = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
        Tick(Time.fixedDeltaTime, gas, turn, Input.GetKey(KeyCode.Space),
            Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
    }

    public void Respawn(Vector3 groundPosition, Quaternion rotation)
    {
        flatGroundY = supportY = groundPosition.y;
        heading = rotation.eulerAngles.y;
        PlanarVelocity = Vector3.zero;
        verticalSpeed = yawSpeed = pedal = steer = handbrake = boostBlend = DriftAmount = 0f;
        shiftRemaining = shiftLength = shiftStartRpm = 0f;
        gearIndex = nextGear = EngineRank = 0;
        grip = RoadGrip;
        groundProjection = 1f;
        Grounded = true;
        nitroEmpty = reversing = Boosting = HandbrakeHeld = false;
        EngineRpm = IdleRpm;
        Nitro = 60f;
        BoostDrainMultiplier = 1f;
        transform.SetPositionAndRotation(groundPosition, Quaternion.Euler(0f, heading, 0f));
    }

    public void Tick(float dt, float throttle, float steering, bool brakeHeld, bool boostHeld)
    {
        if (!(dt > 0f) || float.IsInfinity(dt)) return;
        throttle = Mathf.Clamp(throttle, -1f, 1f);
        steering = Mathf.Clamp(steering, -1f, 1f);
        HandbrakeHeld = brakeHeld;
        int steps = Mathf.Max(1, Mathf.CeilToInt(dt / MaxStep));
        float step = dt / steps;
        for (int i = 0; i < steps; i++)
        {
            pedal = Approach(pedal, throttle, 7f, step);
            steer = Approach(steer, steering, 10f, step);
            handbrake = Approach(handbrake, brakeHeld ? 1f : 0f, brakeHeld ? 16f : 8f, step);
            if (Grounded && PlanarVelocity.sqrMagnitude < .22f * .22f && Mathf.Abs(pedal) > .1f
                && reversing != (pedal < 0f))
            {
                // Finish braking before changing direction. Turning a residual velocity
                // through 180 degrees makes a straight reverse trace a sideways arc.
                PlanarVelocity = Vector3.zero;
                reversing = !reversing;
            }
            if (!boostHeld) nitroEmpty = false;
            Boosting = boostHeld && !nitroEmpty && !reversing && pedal >= -.05f
                && (!Grounded || handbrake < .12f) && Nitro > 0f;
            boostBlend = Approach(boostBlend, Boosting ? 1f : 0f, Boosting ? 12f : 8f, step);
            if (Grounded) DriveOnRoad(step);
            else Fly(step);
            float fuelRate = Boosting ? -BoostDrainPerSecond * Mathf.Clamp01(BoostDrainMultiplier)
                : Grounded ? 1.9f + 21f * DriftAmount : 0f;
            Nitro = Mathf.Clamp(Nitro + step * fuelRate, 0f, 100f);
            if (Nitro <= 0f) { nitroEmpty = true; Boosting = false; }
            Vector3 position = transform.position + PlanarVelocity * step;
            position.y = TrackSurface(position, step);
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, heading, 0f));
        }
    }

    private static float Approach(float current, float target, float rate, float dt) =>
        Mathf.LerpUnclamped(current, target, 1f - Mathf.Exp(-rate * dt));

    private float BoostPull => boostBlend * (3f + EngineRank * .35f);

    private void DriveOnRoad(float dt)
    {
        float speed = PlanarVelocity.magnitude;
        float direction = reversing ? -1f : 1f;
        float demand = pedal * direction;
        float clutch = Gearbox(speed * KmhPerMps, dt);
        float speedLimit = reversing ? ReverseTopKmh : Mathf.Lerp(TopSpeedKmh, BoostTopKmh, boostBlend);
        float taper = Mathf.Clamp01((speedLimit / KmhPerMps - speed) / 2.7f);
        float pull = reversing ? 2.8f : Spec.Acceleration * WheelPull[gearIndex] / WheelPull[0] * (1f + EngineRank * .14f);
        float acceleration = (Mathf.Max(0f, demand) * pull + BoostPull) * taper * clutch;
        float braking = 10.5f * Mathf.Max(0f, -demand) + handbrake * Mathf.Lerp(8f, .85f, Mathf.Abs(steer));
        float resistance = .12f + .00058f * speed * speed;
        resistance += LiftOffDeceleration * (1f-Mathf.Abs(pedal)) * (1f-boostBlend) * (1f-handbrake);
        float grade = verticalSpeed / Mathf.Max(1f, speed);
        resistance += SlopeLoad * grade / (1f + grade * grade);
        float newSpeed = Mathf.Max(0f, speed + (acceleration - braking - resistance) * dt);

        float fast = Mathf.InverseLerp(6f, 38f, speed);
        Vector3 facing = transform.forward * direction;
        Vector3 trajectory = speed > .03f ? PlanarVelocity / speed : facing;
        float slipBeforeTurn = Vector3.SignedAngle(trajectory, facing, Vector3.up);
        float lateralLimit = Mathf.Lerp(TireAcceleration, SlidingAcceleration, handbrake) * Spec.Handling;
        float tireYawLimit = lateralLimit / Mathf.Max(speed, 1f) * Mathf.Rad2Deg;
        float turnRate = Mathf.Min(Mathf.Lerp(100f, 54f, fast) * Spec.Handling, tireYawLimit);
        // Limit sustained chassis rotation to what the tires can follow. The handbrake opens
        // a controlled slip angle while the velocity continues around the corner.
        float driftYaw = Mathf.Clamp((steer * direction * DriftAngle - slipBeforeTurn) * 4f, -65f, 65f);
        float requestedYaw = (steer * direction * turnRate + handbrake * driftYaw) * Mathf.Clamp01(speed / 4.8f);
        yawSpeed = Approach(yawSpeed, requestedYaw, (Mathf.Abs(steer) > .1f ? 8f : 10f) * Spec.Handling, dt);
        heading = Mathf.Repeat(heading + yawSpeed * dt, 360f);
        facing = Quaternion.Euler(0f, heading, 0f) * Vector3.forward * direction;
        grip = Approach(grip, Mathf.Lerp(RoadGrip, SlideGrip, handbrake), 9f, dt);
        float angle = Vector3.SignedAngle(trajectory, facing, Vector3.up);
        // Tire force can redirect only a finite amount of momentum per second.
        float maxTurn = tireYawLimit * dt;
        float correction = Mathf.Clamp(angle * (1f - Mathf.Exp(-grip * dt)), -maxTurn, maxTurn);
        PlanarVelocity = Quaternion.AngleAxis(correction, Vector3.up) * trajectory * newSpeed;
        float slip = Mathf.Abs(angle - correction);
        DriftAmount = reversing ? 0f : handbrake * Mathf.InverseLerp(9f, 34f, slip) * Mathf.InverseLerp(6f, 11f, speed);
    }

    private float Gearbox(float kmh, float dt)
    {
        if (reversing)
        {
            gearIndex = nextGear = 0;
            shiftRemaining = 0f;
        }
        else if (!Shifting)
        {
            nextGear = gearIndex;
            if (gearIndex < UpshiftKmh.Length - 1 && kmh >= UpshiftKmh[gearIndex]) nextGear++;
            else if (gearIndex > 0 && kmh < UpshiftKmh[gearIndex - 1] * .71f) nextGear--;
            if (nextGear != gearIndex)
            {
                shiftLength = nextGear > gearIndex ? UpshiftSeconds : DownshiftSeconds;
                shiftRemaining = shiftLength;
                shiftStartRpm = EngineRpm;
            }
        }
        float roadRpm = kmh * ShiftRpm / UpshiftKmh[nextGear];
        float targetRpm = Mathf.Clamp(Mathf.Max(IdleRpm + 650f * Throttle, roadRpm), IdleRpm, 6200f);
        if (!Shifting)
        {
            EngineRpm = Approach(EngineRpm, targetRpm, 11f, dt);
            return 1f;
        }
        shiftRemaining = Mathf.Max(0f, shiftRemaining - dt);
        float progress = 1f - shiftRemaining / shiftLength;
        EngineRpm = Mathf.SmoothStep(shiftStartRpm, targetRpm, progress);
        if (!Shifting) gearIndex = nextGear;
        return Mathf.SmoothStep(.06f, 1f, Mathf.InverseLerp(.52f, 1f, progress));
    }

    private void Fly(float dt)
    {
        DriftAmount = 0f;
        if (Boosting)
        {
            float speed = PlanarVelocity.magnitude;
            float pull = BoostPull * Mathf.Clamp01((BoostTopKmh / KmhPerMps - speed) / 2.7f);
            Vector3 trajectory = speed > .03f ? PlanarVelocity / speed : transform.forward;
            PlanarVelocity += trajectory * (pull * dt);
        }
        // The driver can rotate the body while its centre of mass follows the launch trajectory.
        yawSpeed = Approach(yawSpeed, steer * 65f * Spec.Handling, 3.4f, dt);
        heading = Mathf.Repeat(heading + yawSpeed * dt, 360f);
        EngineRpm = Approach(EngineRpm, IdleRpm + 3300f * Throttle, 3f, dt);
    }

    private float TrackSurface(Vector3 next, float dt)
    {
        float previousY = transform.position.y;
        float projectedY = previousY + verticalSpeed * dt;
        float ballisticY = projectedY - .5f * Gravity * dt * dt;
        next.y = Grounded ? projectedY : ballisticY;
        // The map selects the reachable layer at the new XZ, including the road underneath a deck.
        float candidate = SurfaceHeight?.Invoke(next, previousY, next.y) ?? flatGroundY;
        float continuousRise = CurbHeight + MaxRoadGrade * PlanarVelocity.magnitude * dt;
        float previousSupport = supportY;
        if (candidate <= previousY + continuousRise) supportY = candidate;

        bool continuous = Mathf.Abs(supportY - previousY) <= continuousRise;
        if (Grounded && continuous && !(ballisticY > supportY + .0001f && LeavesCrest(next)))
        {
            // The chassis takes several steps to respond to a change in wheel grade at a mesh seam.
            float planarSpeed = PlanarVelocity.magnitude;
            float maxClimb = planarSpeed * MaxRoadGrade;
            float wheelRise = Mathf.Clamp((supportY - previousY) / dt, -maxClimb, maxClimb);
            float grade = wheelRise / Mathf.Max(.01f, planarSpeed);
            float projection = Approach(groundProjection, 1f / Mathf.Sqrt(1f + grade * grade), GradeResponse, dt);
            // Horizontal motion follows the changing road angle throughout the climb.
            PlanarVelocity *= projection / groundProjection;
            groundProjection = projection;
            verticalSpeed = Approach(verticalSpeed, wheelRise, 18f, dt);
            return supportY;
        }
        if (Grounded && ballisticY > supportY && verticalSpeed > 0f)
        {
            float planarSpeed = PlanarVelocity.magnitude;
            float climbLimit = planarSpeed * Mathf.Sqrt(Mathf.Max(0f, 1f / (groundProjection * groundProjection) - 1f));
            verticalSpeed = Mathf.Min(verticalSpeed, Mathf.Min(climbLimit, MaxLaunchRise));
        }
        Grounded = false;
        DriftAmount = 0f;
        verticalSpeed -= Gravity * dt;
        // The next sample may be an uphill landing above the previous wheel height.
        // Compare the swept wheel to the old and new contact heights to avoid tunnelling.
        if (ballisticY > supportY || previousY < previousSupport - .001f)
            return ballisticY;
        Grounded = true;
        verticalSpeed = Mathf.Clamp((supportY - previousSupport) / dt,
            -PlanarVelocity.magnitude * MaxRoadGrade, PlanarVelocity.magnitude * MaxRoadGrade);
        float landingGrade = verticalSpeed / Mathf.Max(.01f, PlanarVelocity.magnitude);
        groundProjection = 1f / Mathf.Sqrt(1f + landingGrade * landingGrade);
        grip = SlideGrip;
        return supportY;
    }

    private bool LeavesCrest(Vector3 point)
    {
        if (SurfaceHeight == null) return false;
        float speed = PlanarVelocity.magnitude;
        if (speed < CrestMinSpeed * groundProjection) return false;
        Vector3 axle = PlanarVelocity * CrestLookahead;
        point.y = supportY;
        float rise = verticalSpeed * CrestLookahead;
        float front = SurfaceHeight(point + axle, supportY, supportY + rise);
        float freeWheelY = supportY + rise - .5f * Gravity * CrestLookahead * CrestLookahead;
        if (freeWheelY - front <= SuspensionTravel) return false;
        float mid = SurfaceHeight(point + axle * .5f, supportY, supportY + rise * .5f);
        float midWheelY = supportY + rise * .5f - .125f * Gravity * CrestLookahead * CrestLookahead;
        if (midWheelY - mid <= SuspensionTravel * .25f) return false;
        float rear = SurfaceHeight(point - axle, supportY, supportY - rise);
        return 2f * supportY - rear - front > Gravity * CrestLookahead * CrestLookahead;
    }

    public void ResolveImpact(Vector3 groundPosition, Vector3 outwardNormal)
    {
        outwardNormal.y = 0f;
        outwardNormal.Normalize();
        float inward = Vector3.Dot(PlanarVelocity, outwardNormal);
        if (inward < 0f) PlanarVelocity -= inward * outwardNormal;
        groundPosition.y = transform.position.y;
        transform.position = groundPosition;
    }
}

