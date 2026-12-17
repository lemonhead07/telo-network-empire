using Telo.Sim.Content;
using Telo.Sim.Core;
using Telo.Sim.World;

namespace Telo.Sim.Town;

public enum DeliveryChannel
{
    Phone,
    MailMat,
    FaxRoll,
    DeskRadio,
}

public sealed record DeliveredNote(
    int Seq,
    int Day,
    DeliveryChannel Channel,
    EventKind Kind,
    string Heading,
    string Text,
    string? RefId = null);

public sealed class DeliveryInbox
{
    public const int MaxItems = 48;

    public int TotalEmitted { get; set; }
    public int MailSeenSeq { get; set; }
    public int FaxSeenSeq { get; set; }
    public int RadioSeenSeq { get; set; }
    public List<DeliveredNote> Items { get; set; } = new();
}

/// <summary>
/// Pure simulation rules for IW4 (Story Events Delivered By Things, D51 Rule 6):
/// Routes every GameState.Emit(...) event to a real physical object in your room:
/// - MailMat   (Door-Mat Post &amp; Mail Tray): bank notices, accounts, subscriber letters, charters &amp; early milestones
/// - FaxRoll   (1985 Thermal Desk Fax, Act 1+ / Desk open): fault dispatches, field ops &amp; network milestones
/// - DeskRadio (1983 Transistor Desk Radio): world announcements, valley chatter &amp; live storm broadcasts
/// - Phone     (PIP's handset): PIP dialogue, system saves &amp; quick field tips.
/// </summary>
public static class EventDeliveryRules
{
    public static bool FaxUnlocked(GameState s, ContentDb? c = null)
        => s.ActIndex >= 1 || s.StaffMembers.Count > 0 || (c is not null && Onboarding.DeskOpen(s, c));

    /// <summary>Classify which physical deliverer should receive a sim event.</summary>
    public static DeliveryChannel Route(EventKind kind, string text, bool faxActive)
    {
        if (string.IsNullOrWhiteSpace(text)) return DeliveryChannel.Phone;
        string lower = text.ToLowerInvariant();

        // Explicit physical post always lands on the doormat tray
        if (lower.Contains("letter") || lower.Contains("invoice") || lower.Contains("solicitor")
            || lower.Contains("red ink") || lower.Contains("cancelled") || lower.Contains("grant arrives"))
            return DeliveryChannel.MailMat;

        return kind switch
        {
            EventKind.Announcement => DeliveryChannel.DeskRadio,
            EventKind.Echo         => DeliveryChannel.DeskRadio,
            EventKind.Money        => DeliveryChannel.MailMat,
            EventKind.Ledger       => DeliveryChannel.MailMat,
            EventKind.ActChanged   => DeliveryChannel.MailMat,
            EventKind.Milestone    => faxActive ? DeliveryChannel.FaxRoll : DeliveryChannel.MailMat,
            EventKind.Defect       => faxActive ? DeliveryChannel.FaxRoll : DeliveryChannel.MailMat,
            EventKind.Work         => faxActive ? DeliveryChannel.FaxRoll : DeliveryChannel.Phone,
            _                      => DeliveryChannel.Phone,
        };
    }

    public static string HeadingFor(DeliveryChannel channel, EventKind kind, string text)
    {
        string lower = text.ToLowerInvariant();
        return channel switch
        {
            DeliveryChannel.MailMat => kind switch
            {
                EventKind.ActChanged => "TELO COMPANY CHARTER — NEW ERA",
                EventKind.Ledger     => "SUBSCRIBER LETTER",
                EventKind.Milestone  => "OFFICIAL POST — MILESTONE",
                _ when lower.Contains("red ink") || lower.Contains("bank") => "FIRST COUNTY BANK — OVERDRAFT NOTICE",
                _ when lower.Contains("solicitor") || lower.Contains("invoice") => "SOLICITOR & ACCOUNTS NOTICE",
                _ when lower.Contains("cancelled") => "SUBSCRIBER CANCELLATION LETTER",
                _ => "ACCOUNTS & POSTAL RECEIPT",
            },
            DeliveryChannel.FaxRoll => kind switch
            {
                EventKind.Defect    => "URGENT FAULT DISPATCH — FAX",
                EventKind.Milestone => "NETWORK MILESTONE — TELEX/FAX",
                _                   => "FIELD OPERATIONS SLIP — FAX",
            },
            DeliveryChannel.DeskRadio => kind switch
            {
                EventKind.Announcement => "VALLEY FM — WORLD NEWS BULLETIN",
                _                      => "LOCAL AIRWAVES & EXCHANGE CHATTER",
            },
            _ => "PIP HANDSET",
        };
    }

    /// <summary>Record a newly emitted sim event into the physical room inbox.</summary>
    public static DeliveredNote? Record(GameState s, EventKind kind, string text, string? refId)
    {
        s.Inbox ??= new DeliveryInbox();
        s.Inbox.TotalEmitted++;
        bool faxActive = FaxUnlocked(s);
        var ch = Route(kind, text, faxActive);
        if (ch == DeliveryChannel.Phone) return null;

        var note = new DeliveredNote(
            s.Inbox.TotalEmitted,
            s.Day,
            ch,
            kind,
            HeadingFor(ch, kind, text),
            text,
            refId);
        s.Inbox.Items.Add(note);
        if (s.Inbox.Items.Count > DeliveryInbox.MaxItems)
            s.Inbox.Items.RemoveRange(0, s.Inbox.Items.Count - DeliveryInbox.MaxItems);
        return note;
    }

    public static int SeenSeq(GameState s, DeliveryChannel ch)
    {
        var inbox = s.Inbox;
        if (inbox is null) return 0;
        return ch switch
        {
            DeliveryChannel.MailMat   => inbox.MailSeenSeq,
            DeliveryChannel.FaxRoll   => inbox.FaxSeenSeq,
            DeliveryChannel.DeskRadio => inbox.RadioSeenSeq,
            _ => inbox.TotalEmitted,
        };
    }

    /// <summary>All recorded items for one physical deliverer, newest first.</summary>
    public static List<DeliveredNote> ForChannel(GameState s, DeliveryChannel ch)
    {
        if (s.Inbox is null || s.Inbox.Items.Count == 0) return new();
        return s.Inbox.Items
            .Where(i => i.Channel == ch)
            .OrderByDescending(i => i.Seq)
            .ToList();
    }

    /// <summary>Unread items currently waiting on a physical deliverer.</summary>
    public static int UnreadCount(GameState s, DeliveryChannel ch)
    {
        if (s.Inbox is null || s.Inbox.Items.Count == 0) return 0;
        int seen = SeenSeq(s, ch);
        return s.Inbox.Items.Count(i => i.Channel == ch && i.Seq > seen);
    }

    /// <summary>Mark every waiting item on a physical deliverer as read/heard.</summary>
    public static int MarkRead(GameState s, DeliveryChannel ch)
    {
        if (s.Inbox is null) return 0;
        int unread = UnreadCount(s, ch);
        int latest = s.Inbox.Items.Where(i => i.Channel == ch).Select(i => i.Seq).DefaultIfEmpty(SeenSeq(s, ch)).Max();
        switch (ch)
        {
            case DeliveryChannel.MailMat:   s.Inbox.MailSeenSeq  = Math.Max(s.Inbox.MailSeenSeq, latest); break;
            case DeliveryChannel.FaxRoll:   s.Inbox.FaxSeenSeq   = Math.Max(s.Inbox.FaxSeenSeq, latest); break;
            case DeliveryChannel.DeskRadio: s.Inbox.RadioSeenSeq = Math.Max(s.Inbox.RadioSeenSeq, latest); break;
        }
        return unread;
    }

    /// <summary>Short live broadcast line when the player tunes the 1983 Transistor Desk Radio.</summary>
    public static string TuneRadio(GameState s, ContentDb c)
    {
        MarkRead(s, DeliveryChannel.DeskRadio);
        if (StormRules.Tonight(s, c) && StormRules.Forecast(s, c) is { } forecast)
            return $"VALLEY FM WEATHER ALERT: {forecast}";
        var items = ForChannel(s, DeliveryChannel.DeskRadio);
        if (items.Count > 0)
        {
            var top = items[0];
            return $"VALLEY FM ({s.DateOf(top.Day)}): {top.Text}";
        }
        return $"VALLEY FM ({s.WorldYear}): Quiet static between songs — clear skies over the valley, no news bulletins yet.";
    }
}
