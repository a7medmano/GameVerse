import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { Game, GamesService } from '../games.service';

const CATEGORIES = ['mmorpg', 'shooter', 'sailing', 'permadeath', 'superhero', 'pixel'];
const DEBOUNCE_MS = 300;

@Component({
  selector: 'app-games',
  imports: [FormsModule, RouterLink],
  styles: [
    `
      /* Skeletons: the grid's own shape, painted before the data arrives, so the page never jumps. */
      .skeleton-card {
        border: 1px solid rgba(255, 255, 255, 0.12);
        border-radius: 0.375rem;
        overflow: hidden;
      }
      .skeleton-block {
        background: linear-gradient(90deg, rgba(255, 255, 255, 0.06), rgba(255, 255, 255, 0.14), rgba(255, 255, 255, 0.06));
        background-size: 200% 100%;
        animation: skeleton-sweep 1.2s ease-in-out infinite;
        border-radius: 0.25rem;
      }
      @keyframes skeleton-sweep {
        from {
          background-position: 200% 0;
        }
        to {
          background-position: -200% 0;
        }
      }
      @media (prefers-reduced-motion: reduce) {
        .skeleton-block {
          animation: none;
        }
      }
      .search-wrap {
        position: relative;
      }
      .suggestions {
        position: absolute;
        inset-inline: 0;
        top: calc(100% + 0.25rem);
        z-index: 5;
        background-color: #27282b;
        border: 1px solid rgba(255, 255, 255, 0.14);
        border-radius: 0.5rem;
        overflow: hidden;
      }
      .suggestions button {
        width: 100%;
        text-align: start;
        border: 0;
        background: transparent;
        color: #fff;
        padding: 0.5rem 0.75rem;
      }
      .suggestions button:hover,
      .suggestions button:focus-visible {
        background-color: rgba(255, 193, 7, 0.14);
      }
    `,
  ],
  template: `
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
                    [routerLink]="['/']"
                    [queryParams]="{ category: category }"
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
            <div class="row justify-content-center mb-4">
              <div class="col-12 col-lg-8">
                <div class="search-wrap">
                  <label class="visually-hidden" for="gameSearch">Search games by title</label>
                  <input
                    id="gameSearch"
                    type="search"
                    class="form-control bg-nav text-light border-0 rounded-4 py-3 px-3"
                    placeholder="Search games by title..."
                    autocomplete="off"
                    [ngModel]="term()"
                    (ngModelChange)="onType($event)"
                    (focus)="suggestionsOpen.set(suggestions().length > 0)"
                    (keyup.escape)="suggestionsOpen.set(false)"
                  />
                  @if (searching()) {
                    <i
                      class="fa-solid fa-circle-notch fa-spin position-absolute"
                      style="right: 1rem; top: 1.1rem; color: #ffc107"
                      aria-hidden="true"
                    ></i>
                  }
                  @if (suggestionsOpen() && suggestions().length) {
                    <div class="suggestions" role="listbox" aria-label="Suggested games">
                      @for (s of suggestions(); track s.id) {
                        <button type="button" role="option" (click)="pick(s)">
                          {{ s.title }}
                        </button>
                      }
                    </div>
                  }
                </div>
              </div>
            </div>

            @if (loading()) {
              <div class="row g-4" aria-hidden="true">
                @for (placeholder of skeletons; track $index) {
                  <div class="col-md-6 col-lg-4 col-xl-3">
                    <div class="skeleton-card">
                      <div class="skeleton-block" style="height: 160px"></div>
                      <div class="p-2">
                        <div class="skeleton-block mb-2" style="height: 1rem; width: 70%"></div>
                        <div class="skeleton-block mb-2" style="height: 0.75rem; width: 100%"></div>
                        <div class="skeleton-block" style="height: 0.75rem; width: 55%"></div>
                      </div>
                    </div>
                  </div>
                }
              </div>
              <p class="text-light text-center mt-3" role="status">Loading games...</p>
            } @else if (error()) {
              <div class="text-center text-light py-5" role="alert">
                <i class="fa-solid fa-triangle-exclamation fs-2 text-warning" aria-hidden="true"></i>
                <p class="mt-3 mb-3">{{ error() }}</p>
                <button type="button" class="btn btn-outline-warning text-light" (click)="retry()">
                  Try again
                </button>
              </div>
            } @else if (!games().length) {
              <div class="text-center text-light py-5" role="status">
                <i class="fa-solid fa-magnifying-glass fs-2 opacity-50" aria-hidden="true"></i>
                <p class="mt-3 mb-1">No games match {{ emptyLabel() }}.</p>
                <p class="opacity-75">Try a different title or category.</p>
                <button type="button" class="btn btn-outline-warning text-light" (click)="clearAll()">
                  Clear filters
                </button>
              </div>
            } @else {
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
  /** What is in the search box right now; `query` is the debounced value that actually went to the API. */
  readonly term = signal('');
  readonly query = signal('');
  readonly searching = signal(false);
  readonly suggestions = signal<Game[]>([]);
  readonly suggestionsOpen = signal(false);
  readonly games = signal<Game[]>([]);
  readonly pageSize = 24;
  readonly shown = signal(24);
  readonly selected = signal<Game | null>(null);
  readonly loading = signal(true);
  readonly error = signal('');
  /** Eight placeholders: enough to fill the grid at 1440 without inventing a row count. */
  readonly skeletons = Array.from({ length: 8 });

  private readonly api = inject(GamesService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private debounce?: ReturnType<typeof setTimeout>;
  private requestId = 0;
  private lastKey = '';

  ngOnInit(): void {
    // The address is the state: a reload, a back-navigation and a shared link all land on the same
    // view because nothing is read from a field the address does not carry.
    this.route.queryParamMap.subscribe((params) => {
      const category = params.get('category') || CATEGORIES[0];
      const query = params.get('q') || '';
      const shown = Number(params.get('shown'));
      this.active.set(category);
      this.term.set(query);
      this.shown.set(Number.isInteger(shown) && shown > 0 ? shown : this.pageSize);
      // "Load more" only writes `shown`; that must not refetch the catalogue and throw the grid away.
      const key = `${category}|${query}`;
      if (key === this.lastKey) return;
      this.lastKey = key;
      this.query.set(query);
      void this.load(category, query);
    });

    const requested = Number(this.route.snapshot.queryParamMap.get('game'));
    if (Number.isInteger(requested) && requested > 0) {
      void this.open({ id: requested } as Game);
    }
  }

  /** Typing updates the box at once and the address after a pause, so the history is not one entry per key. */
  onType(value: string): void {
    this.term.set(value);
    this.searching.set(true);
    clearTimeout(this.debounce);
    this.debounce = setTimeout(() => {
      void this.apply({ q: value || null }, true);
      void this.loadSuggestions(value);
    }, DEBOUNCE_MS);
  }

  pick(game: Game): void {
    this.suggestionsOpen.set(false);
    this.term.set(game.title);
    void this.apply({ q: game.title }, true);
  }

  choose(event: Event, category: string): void {
    event.preventDefault();
    if (category === this.active()) return;
    void this.apply({ category, q: null, shown: null }, false);
  }

  clearAll(): void {
    void this.apply({ category: null, q: null, shown: null }, false);
  }

  retry(): void {
    void this.load(this.active(), this.query());
  }

  async open(game: Game): Promise<void> {
    this.selected.set(game);
    try {
      this.selected.set(await this.api.game(game.id));
    } catch {
      // The card's own fields are enough to show something useful.
    }
  }

  close(): void {
    this.selected.set(null);
  }

  visible(): Game[] {
    return this.games().slice(0, this.shown());
  }

  loadMore(): void {
    const next = this.shown() + this.pageSize;
    this.shown.set(next);
    void this.router.navigate([], {
      queryParams: { shown: next },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }

  /** Writes the filters into the address. `replace` keeps a search from filling the back button. */
  private async apply(params: Record<string, string | number | null>, replace: boolean): Promise<void> {
    await this.router.navigate([], {
      queryParams: params,
      queryParamsHandling: 'merge',
      replaceUrl: replace,
    });
  }

  /** Suggestions are their own small request: they must not disturb the grid while the user types. */
  private async loadSuggestions(term: string): Promise<void> {
    if (term.trim().length < 2) {
      this.suggestions.set([]);
      this.suggestionsOpen.set(false);
      this.searching.set(false);
      return;
    }
    try {
      const found = await this.api.load('', term.trim());
      this.suggestions.set(found.slice(0, 5));
      this.suggestionsOpen.set(found.length > 0);
    } catch {
      this.suggestions.set([]);
    } finally {
      this.searching.set(false);
    }
  }

  private async load(category: string, query: string): Promise<void> {
    const id = ++this.requestId;
    this.loading.set(true);
    this.error.set('');
    try {
      const games = await this.api.load(category, query);
      // A slow answer for an old filter must not overwrite a newer one.
      if (id !== this.requestId) return;
      this.games.set(games);
    } catch {
      if (id !== this.requestId) return;
      this.error.set('The games could not be loaded. Try again in a moment.');
      this.games.set([]);
    } finally {
      if (id === this.requestId) this.loading.set(false);
    }
  }

  emptyLabel(): string {
    const parts: string[] = [];
    if (this.query()) parts.push(`"${this.query()}"`);
    if (this.active() && this.query()) parts.push(`in ${this.active()}`);
    return parts.length ? parts.join(' ') : 'this category';
  }
}
