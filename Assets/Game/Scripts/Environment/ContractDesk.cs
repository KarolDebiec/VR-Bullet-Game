using System.Collections.Generic;
using TMPro;
using UnityEngine;

// The contracts that are still to do lie on the desk, one pile for each chapter, and only the one on top of a pile exists.
// With the trigger a pile that is held can be leafed through, so nobody gets stuck on a single job.
// Finished contracts belong to the archive. They are made here too, once somebody looks for them.
public class ContractDesk : MonoBehaviour
{
    public ContractBook book;
    public MenuLevelController menu;
    public CommissionCard model;
    public Transform[] places; // one for each chapter
    public GameObject[] under; // the rest of the pile
    public TextMeshPro[] signs;

    private readonly List<CommissionCard> cards = new List<CommissionCard>();
    private CommissionCard[] top;

    public List<CommissionCard> Cards { get { return cards; } }

    public CommissionCard Find(int number)
    {
        foreach (CommissionCard card in cards)
        {
            if (card.number == number)
            {
                return card;
            }
        }
        return null;
    }

    // Puts the next contract on every pile where the last one is gone.
    public void Fill()
    {
        if (top == null)
        {
            top = new CommissionCard[places.Length];
        }
        for (int chapter = 0; chapter < places.Length; chapter++)
        {
            CommissionCard before = top[chapter];
            if (before == null || before.Filed || JobRecord.IsDone(before.number))
            {
                int last = (chapter + 1) * ContractBook.ChapterSize;
                int next = book.NextUnfinished(before != null ? before.number : last);
                if (JobRecord.IsDone(next) && !JobRecord.IsDone(last))
                {
                    next = last;
                }
                top[chapter] = JobRecord.IsDone(next) ? null : Make(next);
            }
            ShowPile(chapter);
        }
    }

    private void ShowPile(int chapter)
    {
        int left = 0;
        for (int number = chapter * ContractBook.ChapterSize + 1; number <= (chapter + 1) * ContractBook.ChapterSize; number++)
        {
            left += JobRecord.IsDone(number) ? 0 : 1;
        }
        under[chapter].SetActive(left > 1);
        signs[chapter].text = left > 0 ? book.chapters[chapter] : book.chapters[chapter] + ": done";
    }

    public CommissionCard Make(int number)
    {
        Transform place = places[ContractBook.ChapterOf(number)];
        CommissionCard card = Instantiate(model, model.transform.parent);
        card.transform.SetPositionAndRotation(place.position, place.rotation);
        card.desk = this;
        card.Show(book.Find(number));
        cards.Add(card);
        menu.AddCommission(card.gameObject);
        card.gameObject.SetActive(true);
        return card;
    }

    // Only while the game is developed: a job that was forgotten has its place in a pile again, not in the archive.
    public void ThrowAway(CommissionCard card)
    {
        cards.Remove(card);
        menu.RemoveCommission(card.gameObject);
        Destroy(card.gameObject);
    }

    public bool CanLeaf(CommissionCard card)
    {
        return !card.Filed && card.number > 0 && !card.Done && book.NextUnfinished(card.number) != card.number;
    }

    public bool Leaf(CommissionCard card)
    {
        if (!CanLeaf(card))
        {
            return false;
        }
        card.Show(book.Find(book.NextUnfinished(card.number)));
        return true;
    }
}
