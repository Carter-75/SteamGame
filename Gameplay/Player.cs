using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SteamGame.UI;

namespace SteamGame.Gameplay;

public sealed class Player
{
    private const float MoveSpeed = 240f;
    private const float GroundAccel = 18f;
    private const float AirAccel = 6f;
    private const float Gravity = 1800f;
    private const float JumpVelocity = -560f;
    private const float WallSlideSpeed = 260f;
    private const float WallJumpVelocityX = 320f;
    private const float WallJumpVelocityY = -520f;
    private const float WallClimbSpeed = 180f;
    private const float WallJumpCooldownSeconds = 0.2f;

    public Vector2 Position;
    public Vector2 Velocity;
    public Vector2 Size = new(26f, 54f);
    public bool IsGrounded { get; private set; }
    public bool IsWallSliding { get; private set; }

    private bool _touchingWallLeft;
    private bool _touchingWallRight;
    private float _wallJumpCooldown;

    public Player(Vector2 startPosition)
    {
        Position = startPosition;
    }

    public void Update(GameTime gameTime, InputState input, float groundY, IEnumerable<OrientedRect> colliders, float movementMultiplier = 1f)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _wallJumpCooldown = MathF.Max(0f, _wallJumpCooldown - dt);
        float speedScale = MathHelper.Clamp(movementMultiplier, 0.4f, 1f);
        float targetSpeed = 0f;

        if (input.IsKeyDown(Keys.A) || input.IsKeyDown(Keys.Left))
        {
            targetSpeed -= MoveSpeed * speedScale;
        }

        if (input.IsKeyDown(Keys.D) || input.IsKeyDown(Keys.Right))
        {
            targetSpeed += MoveSpeed * speedScale;
        }

        float accel = IsGrounded ? GroundAccel : AirAccel;
        float lerpFactor = 1f - MathF.Exp(-accel * dt);
        Velocity.X = MathHelper.Lerp(Velocity.X, targetSpeed, lerpFactor);

        bool jumpPressed = input.IsNewKeyPress(Keys.Space) || input.IsNewKeyPress(Keys.Up);
        bool jumpHeld = input.IsKeyDown(Keys.Space) || input.IsKeyDown(Keys.Up) || input.IsKeyDown(Keys.W);
        bool movingLeft = input.IsKeyDown(Keys.A) || input.IsKeyDown(Keys.Left);
        bool movingRight = input.IsKeyDown(Keys.D) || input.IsKeyDown(Keys.Right);
        bool movingUp = input.IsKeyDown(Keys.W) || input.IsKeyDown(Keys.Up);

        if (IsGrounded && jumpPressed)
        {
            Velocity.Y = JumpVelocity;
            IsGrounded = false;
        }

        Velocity.Y += Gravity * dt;

        Vector2 newPosition = Position + Velocity * dt;
        _touchingWallLeft = false;
        _touchingWallRight = false;
        IsGrounded = false;

        OrientedRect playerRect = OrientedRect.FromPositionSize(newPosition, Size, 0f);
        foreach (OrientedRect collider in colliders)
        {
            if (!Collision2D.TryGetMTV(playerRect, collider, out Vector2 mtv))
            {
                continue;
            }

            newPosition += mtv;
            playerRect = OrientedRect.FromPositionSize(newPosition, Size, 0f);

            if (MathF.Abs(mtv.X) > MathF.Abs(mtv.Y))
            {
                if (mtv.X > 0f)
                {
                    _touchingWallLeft = true;
                }
                else if (mtv.X < 0f)
                {
                    _touchingWallRight = true;
                }

                Velocity.X = 0f;
            }
            else
            {
                if (mtv.Y < 0f)
                {
                    IsGrounded = true;
                }

                Velocity.Y = 0f;
            }
        }

        float floor = groundY - Size.Y;
        if (newPosition.Y >= floor)
        {
            newPosition.Y = floor;
            Velocity.Y = 0f;
            IsGrounded = true;
        }

        bool touchingWall = _touchingWallLeft || _touchingWallRight;
        bool holdingIntoWall = (_touchingWallLeft && movingLeft) || (_touchingWallRight && movingRight);

        if (!IsGrounded && touchingWall && holdingIntoWall)
        {
            IsWallSliding = true;
            if (movingUp)
            {
                Velocity.Y = -WallClimbSpeed;
            }
            else if (Velocity.Y > WallSlideSpeed)
            {
                Velocity.Y = WallSlideSpeed;
            }

            if (jumpPressed && _wallJumpCooldown <= 0f)
            {
                float direction = _touchingWallLeft ? 1f : -1f;
                Velocity.X = WallJumpVelocityX * direction;
                Velocity.Y = WallJumpVelocityY;
                _wallJumpCooldown = WallJumpCooldownSeconds;
                IsWallSliding = false;
            }
        }
        else
        {
            IsWallSliding = false;
        }

        Position = newPosition;
    }

    public void Draw(SpriteBatch spriteBatch, Texture2D pixel, Color bodyColor, Color rimColor, float timeSeconds)
    {
        Vector2 center = new(Position.X + Size.X * 0.5f, Position.Y + Size.Y * 0.5f);
        float swing = MathF.Sin(timeSeconds * (Math.Abs(Velocity.X) > 5f ? 8f : 2f)) * 0.5f;

        Vector2 torsoSize = new(18f, 28f);
        Vector2 headSize = new(12f, 12f);
        Vector2 torsoPos = new(center.X - torsoSize.X * 0.5f, Position.Y + 14f);
        Vector2 headPos = new(center.X - headSize.X * 0.5f, torsoPos.Y - headSize.Y - 4f);

        Rectangle torso = new((int)torsoPos.X, (int)torsoPos.Y, (int)torsoSize.X, (int)torsoSize.Y);
        Rectangle head = new((int)headPos.X, (int)headPos.Y, (int)headSize.X, (int)headSize.Y);

        Rectangle rimTorso = new(torso.X - 2, torso.Y - 2, torso.Width + 4, torso.Height + 4);
        Rectangle rimHead = new(head.X - 2, head.Y - 2, head.Width + 4, head.Height + 4);

        spriteBatch.Draw(pixel, rimTorso, rimColor * 0.3f);
        spriteBatch.Draw(pixel, rimHead, rimColor * 0.3f);

        spriteBatch.Draw(pixel, head, bodyColor);
        spriteBatch.Draw(pixel, torso, bodyColor);

        Vector2 hip = new(center.X, torsoPos.Y + torsoSize.Y - 2f);
        Vector2 leftLeg = hip + new Vector2(-5f, 0f);
        Vector2 rightLeg = hip + new Vector2(5f, 0f);
        DrawLimb(spriteBatch, pixel, leftLeg, leftLeg + new Vector2(-3f, 18f + swing * 4f), bodyColor);
        DrawLimb(spriteBatch, pixel, rightLeg, rightLeg + new Vector2(3f, 18f - swing * 4f), bodyColor);

        Vector2 shoulder = new(center.X, torsoPos.Y + 6f);
        Vector2 leftArm = shoulder + new Vector2(-7f, 0f);
        Vector2 rightArm = shoulder + new Vector2(7f, 0f);
        DrawLimb(spriteBatch, pixel, leftArm, leftArm + new Vector2(-6f, 12f - swing * 3f), bodyColor);
        DrawLimb(spriteBatch, pixel, rightArm, rightArm + new Vector2(6f, 12f + swing * 3f), bodyColor);
    }

    private static void DrawLimb(SpriteBatch spriteBatch, Texture2D pixel, Vector2 start, Vector2 end, Color color)
    {
        Vector2 delta = end - start;
        float length = delta.Length();
        float rotation = MathF.Atan2(delta.Y, delta.X);
        Rectangle rect = new((int)start.X, (int)start.Y, (int)length, 3);
        spriteBatch.Draw(pixel, rect, null, color, rotation, Vector2.Zero, SpriteEffects.None, 0f);
    }

    public Vector2 Center => new(Position.X + Size.X * 0.5f, Position.Y + Size.Y * 0.5f);

    public Rectangle Bounds => GetBoundsAt(Position);

    private Rectangle GetBoundsAt(Vector2 position)
    {
        return new Rectangle((int)position.X, (int)position.Y, (int)Size.X, (int)Size.Y);
    }
}
