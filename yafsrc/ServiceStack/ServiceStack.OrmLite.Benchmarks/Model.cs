namespace ServiceStack.OrmLite.Benchmarks;

using System.ComponentModel.DataAnnotations.Schema;

using ServiceStack.DataAnnotations;

/// <summary>A member, shaped like YAF's User table.</summary>
[Alias("Member")]
[System.ComponentModel.DataAnnotations.Schema.Table("Member")]
public class Member
{
    [AutoIncrement]
    [PrimaryKey]
    [System.ComponentModel.DataAnnotations.Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [StringLength(255)]
    public string Name { get; set; } = "";

    [StringLength(255)]
    public string? Email { get; set; }

    public DateTime Joined { get; set; }

    public int NumPosts { get; set; }

    public int Flags { get; set; }
}

/// <summary>A topic, shaped like YAF's Topic table.</summary>
[Alias("Topic")]
[System.ComponentModel.DataAnnotations.Schema.Table("Topic")]
public class Topic
{
    [AutoIncrement]
    [PrimaryKey]
    [System.ComponentModel.DataAnnotations.Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Index]
    public int ForumId { get; set; }

    public int MemberId { get; set; }

    [StringLength(255)]
    public string Title { get; set; } = "";

    [StringLength(255)]
    public string? Description { get; set; }

    public DateTime Posted { get; set; }

    public DateTime? LastPosted { get; set; }

    public int Views { get; set; }

    public int NumPosts { get; set; }

    public int Flags { get; set; }
}

/// <summary>The row of a topic list (join with the member).</summary>
public class TopicRow
{
    public int Id { get; set; }

    public string Title { get; set; } = "";

    public DateTime? LastPosted { get; set; }

    public int NumPosts { get; set; }

    public string MemberName { get; set; } = "";
}
