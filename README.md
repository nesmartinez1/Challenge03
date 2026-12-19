# Challenge 03: Advanced Movement

A character controller built with Unity's Input System that adds advanced moves: sprinting, jumping, double jumping, dodging, and shooting, on top of moving with WASD/arrows and turning with the mouse.

![Demo](images/demo.gif)

## 1. Action matrix

| Action | Mappings |
|---|---|
| Horizontal movement | A and D keys, Left and Right arrows, gamepad left stick |
| Vertical movement | W and S keys, Up and Down arrows, gamepad left stick |
| Shoot | Left mouse button, gamepad right trigger |
| Jump | Space, gamepad South button (press again in the air to double jump) |
| Look | Mouse movement, gamepad right stick |
| Sprint | Hold Left Shift, gamepad left stick press |
| Dodge | Left Ctrl, gamepad East button |

## 2. Scene setup
1. Created a new Universal 3D project with a Plane as the floor.
2. Added a Capsule as the character, removed its Capsule Collider, and added a Character Controller, which handles collisions and walking on the floor.
3. Added a small cube as a visor on the front of the capsule so its rotation is visible.
4. Made the Main Camera a child of the capsule, behind and above it, so it follows the character.
5. Created a small Sphere with a Rigidbody as the projectile prefab, and an empty FirePoint object in front of the character where projectiles spawn.

## 3. The script:
The script defines one InputAction per row of the action matrix, each with its keyboard, mouse, and gamepad bindings. This way, each action works the same no matter which device triggers it.

- Move: reads a 2D value from WASD, the arrows, or the left stick, and moves the character relative to the direction it faces.
- Look: rotates the character around its Y axis with the mouse or right stick.
- Sprint: while Shift is held, the movement speed increases from 4 to 8.
- Jump and double jump: pressing Jump gives an upward speed calculated with so the character reaches the exact jump height. A counter allows a second jump in the air and resets on landing.
- Dodge: a quick burst of speed in the movement direction (or backward if standing still) for 0.2 seconds, with a cooldown so it can't be spammed.
- Shoot: spawns a projectile at the FirePoint and launches it forward. Projectiles are destroyed after 3 seconds so they don't pile up.