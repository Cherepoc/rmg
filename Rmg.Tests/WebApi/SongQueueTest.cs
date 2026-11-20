using System.Net;
using Rmg.WebApi.Songs;

namespace Rmg.Tests.WebApi;

public sealed class SongQueueTest
{
    [Test]
    public async Task AsManyAsItMakesAtOnce_AreGivenTheirTurns_AndTheNextWaits()
    {
        var queue = new SongQueue(2, 10, 10);

        var first = await queue.Enter("a", CancellationToken.None);
        var second = await queue.Enter("b", CancellationToken.None);
        var third = queue.Enter("c", CancellationToken.None);

        await Assert.That(first.Refusal).IsNull();
        await Assert.That(second.Refusal).IsNull();
        await Assert.That(await IsWaiting(third)).IsTrue();
        // as the queue holds it, whatever the pool's threads: two making, one waiting
        await Assert.That(queue.Load).IsEqualTo((2, 1));

        first.Dispose();
        await Assert.That((await third).Refusal).IsNull();
    }

    [Test]
    public async Task AClientAskingForMany_DelaysAnotherByOneSong_NotByAllOfItsOwn()
    {
        var queue = new SongQueue(1, 10, 10);
        var making = await queue.Enter("a", CancellationToken.None);
        var many = Enumerable.Range(0, 5).Select(_ => queue.Enter("a", CancellationToken.None)).ToArray();
        var other = queue.Enter("b", CancellationToken.None);

        making.Dispose();
        (await many[0]).Dispose();

        await Assert.That(await IsGiven(other)).IsTrue();
        await Assert.That(await IsWaiting(many[1])).IsTrue();
        // and as the queue holds it, whatever the pool's threads: one making, the rest of many waiting
        await Assert.That(queue.Load).IsEqualTo((1, 4));
    }

    [Test]
    public async Task AClient_MayKeepOnlySoManyWaiting_AndAllTogether_OnlySoMany()
    {
        var queue = new SongQueue(1, 2, 2);
        await queue.Enter("a", CancellationToken.None);
        _ = queue.Enter("a", CancellationToken.None);
        _ = queue.Enter("a", CancellationToken.None);

        await Assert.That((await queue.Enter("a", CancellationToken.None)).Refusal).IsEqualTo(SongQueue.Refusal.Client);

        // the room full of a's two, b one fewer than a would have: a's newest makes way
        var made = queue.Enter("b", CancellationToken.None);
        await Assert.That(await IsWaiting(made)).IsTrue();
        // one making, a's first and b waiting
        await Assert.That(queue.Load).IsEqualTo((1, 2));
        // and c, which would wait as many as a and b, is turned away
        await Assert.That((await queue.Enter("c", CancellationToken.None)).Refusal).IsEqualTo(SongQueue.Refusal.Full);
    }

    [Test]
    public async Task AFullRoom_MakesWayForANewcomer_ByTheNewestOfTheLongestLine()
    {
        // a 2-core server, 8 waiting, 4 a client: a and b keeping theirs waiting shut nobody out
        var queue = new SongQueue(2, 8, 4);
        await queue.Enter("a", CancellationToken.None);
        await queue.Enter("b", CancellationToken.None);
        var a = Enumerable.Range(0, 4).Select(_ => queue.Enter("a", CancellationToken.None)).ToArray();
        var b = Enumerable.Range(0, 4).Select(_ => queue.Enter("b", CancellationToken.None)).ToArray();

        var c = queue.Enter("c", CancellationToken.None);
        await Assert.That(await IsWaiting(c)).IsTrue();
        await Assert.That((await a[3]).Refusal).IsEqualTo(SongQueue.Refusal.Full);
        await Assert.That(await IsWaiting(b[3])).IsTrue();
        await Assert.That(queue.Load).IsEqualTo((2, 8));
    }

    [Test]
    public async Task OneThatGivesUpWaiting_LeavesItsLine_AndTakesNoTurn()
    {
        var queue = new SongQueue(1, 1, 1);
        var making = await queue.Enter("a", CancellationToken.None);
        using var cancellation = new CancellationTokenSource();
        var givingUp = queue.Enter("b", cancellation.Token);

        await cancellation.CancelAsync();
        await Assert.That(async () => await givingUp).Throws<OperationCanceledException>();

        // its place is free again, and the turn goes to the one waiting in it
        var next = queue.Enter("c", CancellationToken.None);
        making.Dispose();
        await Assert.That((await next).Refusal).IsNull();
    }

    /// <summary>A turn let go of while nobody waits gives its core back, so that the next song is made at once.</summary>
    [Test]
    public async Task ATurnLetGoOf_WithNobodyWaiting_GivesItsCoreBack()
    {
        var queue = new SongQueue(1, 1, 1);
        var making = await queue.Enter("a", CancellationToken.None);
        making.Dispose();

        await Assert.That(queue.Load).IsEqualTo((0, 0));
        var next = queue.Enter("b", CancellationToken.None);
        await Assert.That(next.IsCompletedSuccessfully).IsTrue();
        await Assert.That((await next).Refusal).IsNull();
    }

    [Test]
    public async Task ATurnLetGoOfTwice_FreesOneSongOnly()
    {
        var queue = new SongQueue(1, 10, 10);
        var making = await queue.Enter("a", CancellationToken.None);
        var first = queue.Enter("b", CancellationToken.None);
        var second = queue.Enter("c", CancellationToken.None);

        making.Dispose();
        making.Dispose();

        await Assert.That(await IsGiven(first)).IsTrue();
        await Assert.That(await IsWaiting(second)).IsTrue();
        await Assert.That(queue.Load).IsEqualTo((1, 1));
    }

    // a turn is handed over at once, but the song's wait for it ends on a thread of the pool, so one given is waited for,
    // generously, and one waiting is still so a moment later
    // a turn arriving within a minute: given in milliseconds, its continuation may wait well past ten seconds for a thread
    // while the corpus's tests keep every core busy, and a turn never given costs the wait alone
    private static async Task<bool> IsGiven(Task<SongQueue.Turn> turn)
    {
        return await Task.WhenAny(turn, Task.Delay(60_000)) == turn;
    }

    private static async Task<bool> IsWaiting(Task<SongQueue.Turn> turn)
    {
        return await Task.WhenAny(turn, Task.Delay(200)) != turn;
    }

    [Test]
    [Arguments("203.0.113.7", "203.0.113.7")]
    [Arguments("::ffff:203.0.113.7", "203.0.113.7")]
    [Arguments("2001:db8:1:2:aaaa:bbbb:cccc:dddd", "2001:db8:1:2::/64")]
    [Arguments("2001:db8:1:2::1", "2001:db8:1:2::/64")]
    public async Task AClient_IsItsAddress_OrItsIPv6Network(string address, string client)
    {
        await Assert.That(SongQueue.ClientOf(IPAddress.Parse(address))).IsEqualTo(client);
    }

    [Test]
    public async Task ARequestOfNoAddress_IsOneClient()
    {
        await Assert.That(SongQueue.ClientOf(null)).IsEqualTo("unknown");
    }
}
