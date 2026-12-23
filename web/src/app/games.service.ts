import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '../environments/environment';

export interface Game {
  id: number;
  title: string;
  thumbnail?: string;
  shortDescription?: string;
  description?: string;
  genre?: string;
  platform?: string;
  publisher?: string;
  developer?: string;
  releaseDate?: string;
  status?: string;
  gameUrl?: string;
  profileUrl?: string;
}

/** What the page reads. The catalogue key lives on the server; the browser never sees it. */
@Injectable({ providedIn: 'root' })
export class GamesService {
  private readonly base = `${environment.apiUrl}/api/games`;

  constructor(private readonly http: HttpClient) {}

  async load(category: string, query = ''): Promise<Game[]> {
    const params = new URLSearchParams();
    if (category) params.set('category', category);
    if (query) params.set('q', query);
    const answer = await firstValueFrom(
      this.http.get<{ count: number; games: Game[] }>(`${this.base}?${params.toString()}`),
    );
    return answer.games;
  }

  async game(id: number): Promise<Game> {
    return firstValueFrom(this.http.get<Game>(`${this.base}/${id}`));
  }
}
