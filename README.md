# GameVerse

This branch holds the original static GameVerse page: HTML, CSS, Bootstrap and vanilla JavaScript, with the game catalogue fetched straight from the browser.

The current version is an Angular 22 app with its own ASP.NET Core 11 API, which holds the game key on the server and keeps the catalogue in a table:

- App: https://gameverse-ng.onrender.com
- Code: https://github.com/a7medmano/GameVerse/tree/angular-api

## Run this branch

Open `index.html`, or serve the folder (`python3 -m http.server`) and open it in a browser. The page reads the catalogue from the game API directly, so it needs its own key in the page's script to show data.

No tests on this branch; it is kept for reference.
