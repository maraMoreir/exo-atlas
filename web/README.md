# ExoAtlas Web

Frontend do ExoAtlas: React 19, Vite 8, TypeScript, React Router 8 e TanStack Query. Sem biblioteca de gráficos nem
de 3D: o buraco negro é um shader WebGL próprio (`src/components/BlackHole.tsx`) e os gráficos são SVG.

```bash
npm install
npm run dev        # http://localhost:5173, com /api repassado para EXOATLAS_API_URL (padrão http://localhost:5080)
npm run build      # checagem de tipos + build em dist/
```

Veja a seção "Frontend" no README da raiz para rotas, configuração e deploy.
