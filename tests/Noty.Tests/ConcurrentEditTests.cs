using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Noty.Core;
using Noty.Deck;
using Noty.Editor;
using Noty.Interop;
using Noty.Windows;
using NUnit.Framework;

namespace Noty.Tests;

/// The same note can be open in the deck and in All Notes at once. Neither may put
/// its own stale copy back over what was written in the other.
[Apartment(ApartmentState.STA)]
public sealed class ConcurrentEditTests
{
    [OneTimeSetUp]
    public void StartWpf()
    {
        if (Application.Current is null) _ = new Application();
    }

    [Test]
    public void All_Notes_does_not_undo_an_edit_made_in_the_deck()
    {
        var note = NoteStore.Shared.Create("old");
        var library = new LibraryWindow();
        try
        {
            Pump();
            NoteStore.Shared.UpdateBody(note.Id, "# Set Theory\nold");
            Pump();
            Assert.That(NoteStore.Shared.Get(note.Id)!.Body, Is.EqualTo("# Set Theory\nold"));
        }
        finally
        {
            library.Close();
            NoteStore.Shared.UpdateBody(note.Id, "");
            NoteStore.Shared.DiscardIfEmpty(note.Id);
        }
    }

    [Test]
    public void The_deck_does_not_undo_an_edit_made_in_All_Notes()
    {
        var note = NoteStore.Shared.Create("old");
        var deck = new DeckController(Screens.All()[0]);
        try
        {
            var editor = new NoteEditorControl(note, deck, onRight: true);
            NoteStore.Shared.UpdateBody(note.Id, "new");
            editor.RefreshChrome(NoteStore.Shared.Get(note.Id)!);
            Assert.That(editor.TextForTests, Is.EqualTo("new"));

            NoteStore.Shared.UpdateBody(note.Id, "newer");
            editor.Flush();
            Assert.That(NoteStore.Shared.Get(note.Id)!.Body, Is.EqualTo("newer"));
        }
        finally
        {
            deck.Dispose();
            NoteStore.Shared.UpdateBody(note.Id, "");
            NoteStore.Shared.DiscardIfEmpty(note.Id);
        }
    }

    private static void Pump() =>
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
}
