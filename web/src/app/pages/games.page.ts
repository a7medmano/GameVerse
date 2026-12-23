import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { Game, GamesService } from '../games.service';

const CATEGORIES = ['mmorpg', 'shooter', 'sailing', 'permadeath', 'superhero', 'pixel'];

@Component({
  selector: 'app-games',
  template: `
    @if (loading()) {
      <section
        id="sectionReload"
        class="position-absolute top-0 bottom-0 start-0 end-0 z-3 d-flex justify-content-center align-items-center"
      >
        <i class="fa-solid fa-circle-notch fa-spin"></i>
      </section>
    }

    <section id="sectionGames" class="bg-game-dark" [class.d-none]="selected()">
      <header>
        <img src="image/wraper.png" alt="bg-gamer" class="w-100" />
      </header>

      <nav class="navbar navbar-expand-lg position-sticky top-0 col-md-6 col-lg-9 mx-auto z-2">
        <div class="container bg-nav rounded-4 py-1">
          <div class="navbar-brand text-light d-flex align-items-center">
            <img src="image/logo-sm.png" alt="logo" />
            <h1 class="h5 fs-3 ms-2">GAME REVIEWS</h1>
          </div>
          <button
            class="navbar-toggler"
            type="button"
            data-bs-toggle="collapse"
            data-bs-target="#navbarSupportedContent"
            aria-controls="navbarSupportedContent"
            aria-expanded="false"
            aria-label="Toggle navigation"
          >
            <span class="navbar-toggler-icon"></span>
          </button>
          <div class="collapse navbar-collapse" id="navbarSupportedContent">
            <ul class="navbar-nav ms-auto mb-2 mb-lg-0 text-uppercase">
              @for (category of categories; track category) {
                <li class="nav-item">
                  <a
                    class="nav-link text-light"
                    [class.active]="category === active()"
                    [attr.aria-current]="category === active() ? 'page' : null"
                    href="#"
                    (click)="choose($event, category)"
                    >{{ category }}</a
                  >
                </li>
              }
            </ul>
          </div>
        </div>
      </nav>

      <main>
        <div class="py-5">
          <div class="container">
            @if (error()) {
              <p class="text-light text-center">{{ error() }}</p>
            }
            <div class="row g-4">
              @for (game of visible(); track game.id) {
                <div class="col-md-6 col-lg-4 col-xl-3">
                  <div
                    class="item border border-2 text-light rounded-2 p-0 d-flex flex-column justify-content-between"
                    role="button"
                    tabindex="0"
                    (click)="open(game)"
                    (keyup.enter)="open(game)"
                  >
                    <div class="p-2">
                      <img [src]="game.thumbnail" [alt]="game.title" class="w-100 rounded-top-2" />
                      <div class="d-flex justify-content-between align-items-center mt-3">
                        <h3>{{ game.title }}</h3>
                        <span>Free</span>
                      </div>
                      <p>{{ game.shortDescription }}</p>
                    </div>
                    <footer class="d-flex justify-content-between align-items-center px-2 py-1">
                      <span>{{ game.genre }}</span>
                      <span>{{ game.platform }}</span>
                    </footer>
                  </div>
                </div>
              }
            </div>
            @if (visible().length < games().length) {
              <div class="load-more">
                <button type="button" class="btn btn-outline-warning text-light" (click)="loadMore()">
                  Load more games ({{ visible().length }} of {{ games().length }})
                </button>
              </div>
            }
          </div>
        </div>
      </main>
    </section>

    <section id="sectionDetails" class="bg-details-dark vh-100" [class.d-none]="!selected()">
      <div class="container">
        @if (selected(); as game) {
          <div class="details-bar d-flex justify-content-between align-items-center text-light">
            <h5 class="navbar-brand mb-0">Details Game</h5>
            <i class="fa fa-xmark" role="button" tabindex="0" aria-label="Close details"
               (click)="close()" (keyup.enter)="close()"></i>
          </div>
          <div class="row justify-content-between">
            <div class="col-md-4">
              <img [src]="game.thumbnail" [alt]="game.title" class="w-100" />
            </div>
            <div class="col-md-8 text-light">
              <h5 class="h3">Title: {{ game.title }}</h5>
              <p>Category: <span>{{ game.genre }}</span></p>
              <p>Platform: <span>{{ game.platform }}</span></p>
              <p>Status: <span>{{ game.status }}</span></p>
              <p>{{ game.description }}</p>
              <a class="btn btn-outline-warning text-light" target="_blank" [href]="game.gameUrl">show Game</a>
            </div>
          </div>
        }
      </div>
    </section>
  `,
})
export class GamesPage implements OnInit {
  readonly categories = CATEGORIES;
  readonly active = signal('mmorpg');
  readonly games = signal<Game[]>([]);
  /** One page of the grid. The catalogue can be hundreds of games; a phone should not scroll them all. */
  readonly pageSize = 24;
  readonly shown = signal(24);
  readonly selected = signal<Game | null>(null);
  readonly loading = signal(true);
  readonly error = signal('');

  private readonly api = inject(GamesService);
  private readonly route = inject(ActivatedRoute);

  ngOnInit(): void {
    void this.load(this.active());

    // A link can point straight at one game: /?game=452 opens its details, which also means the
    // panel can be checked without a click.
    const requested = Number(this.route.snapshot.queryParamMap.get('game'));
    if (Number.isInteger(requested) && requested > 0) {
      void this.open({ id: requested } as Game);
    }
  }

  choose(event: Event, category: string): void {
    event.preventDefault();
    if (category === this.active()) return;
    this.active.set(category);
    void this.load(category);
  }

  async open(game: Game): Promise<void> {
    this.selected.set(game);
    try {
      // The list carries no long description, so the game's own record is fetched for the detail view.
      this.selected.set(await this.api.game(game.id));
    } catch {
      // The card's own fields are enough to show something useful.
    }
  }

  close(): void {
    this.selected.set(null);
  }

  /** The games currently on screen: the first `shown` of the category. */
  visible(): Game[] {
    return this.games().slice(0, this.shown());
  }

  loadMore(): void {
    this.shown.update((n) => n + this.pageSize);
  }

  private async load(category: string): Promise<void> {
    this.loading.set(true);
    this.error.set('');
    // A new category starts from the first page again.
    this.shown.set(this.pageSize);
    try {
      this.games.set(await this.api.load(category));
    } catch {
      this.error.set('The games could not be loaded. Try again in a moment.');
      this.games.set([]);
    } finally {
      this.loading.set(false);
    }
  }
}
