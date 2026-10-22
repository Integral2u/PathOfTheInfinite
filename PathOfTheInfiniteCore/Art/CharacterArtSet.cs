namespace PathOfTheInfiniteCore.Art;

/// <summary>
/// One character or enemy's tile set — three static art assets described by path, so a new
/// character/enemy is "drop images + add a JSON entry," never a code change. This is a
/// plain, JSON-serializable POCO for exactly that reason.
/// <see cref="DrawnFacingLeft"/> records which way the source art was actually drawn
/// facing — <c>CharacterPortrait</c> uses it to decide whether an instance needs a
/// horizontal flip, so the same art asset can face either direction (player facing right
/// toward the enemy's page, enemy facing left toward the player's, across the book spine).
/// </summary>
public sealed record CharacterArtSet(
    string Name,
    string StandingImagePath,
    string AttackingImagePath,
    string FaceImagePath,
    bool DrawnFacingLeft = false);

public enum CharacterPose { Standing, Attacking }
