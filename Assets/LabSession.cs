using System.Collections.Generic;

public sealed class LabSession
{
    public static readonly string[] Bones = { "Humerus", "Radius", "Ulna" };
    public static readonly string[] Clues = {
        "This bone runs from the shoulder to the elbow.",
        "This forearm bone lies on the thumb side in anatomical position.",
        "This forearm bone forms the prominent point of the elbow."
    };
    public static readonly string[] Details = {
        "The rounded head meets the shoulder socket. The lower end articulates with both forearm bones at the elbow.",
        "Look for the small, disc-shaped head near the elbow and the wider end near the wrist.",
        "Look for the hooked upper end at the elbow and the narrow end near the wrist."
    };
    public static readonly int[] Order = { 1, 2, 0 };
    public readonly List<string> Attempts = new List<string>();
    public readonly List<string> Reports = new List<string>();
    public int Question { get; private set; }
    public int FirstTry { get; private set; }
    public int Misses { get; private set; }
    public int LastWrong { get; private set; }
    public bool Correct { get; private set; }
    public bool Offer { get; private set; }
    public bool Muted { get; private set; }
    private readonly int[] errorsByChoice = new int[3];

    public bool Finished => Question == Order.Length;
    public int Target => Order[Question];

    public void Answer(int choice)
    {
        if (Finished || Correct) return;
        Correct = choice == Target;
        Attempts.Add("Q" + (Question + 1) + "  " + Bones[choice] + (Correct ? "  /  Correct" : "  /  Try again"));
        if (Correct)
        {
            if (Misses == 0) FirstTry++;
            Offer = false;
            return;
        }
        Misses++;
        LastWrong = choice;
        Offer = !Muted && ++errorsByChoice[choice] >= 2;
    }

    public void Reject()
    {
        Offer = false;
        Muted = true;
    }

    public void Next()
    {
        if (!Correct || Finished) return;
        Question++;
        Correct = false;
        Misses = 0;
        System.Array.Clear(errorsByChoice, 0, errorsByChoice.Length);
    }
}
