### Changed

- The Vite dev server is pinned to port `5173` and `npm run preview` to `4173`, both with `strictPort`, so a port another local project already holds makes Vite fail at start instead of moving to the next free port, which the API's Development-only `ViteDev` CORS origin would reject. The **Ports** table in `README.md` now lists the preview port and the two synthetic browser/privacy test hosts (`8185`, `8186`), and describes the local host ports as this project's slot in a shared allocation, with new local ports taken from the block `41000`–`41099`.
