# ResumeSphere Frontend

This directory contains the active React + Vite frontend.

For the full stack setup, backend configuration, and AI service startup steps, see the top-level [README](../README.md).

## Frontend Setup

```bash
cp .env.example .env
npm install
npm run dev
```

The frontend expects `VITE_API_URL` to point to the backend API, typically:

```bash
VITE_API_URL=http://localhost:5000/api
```

The backend supports a project-local `.env` file as well. See the top-level README for the backend template and startup steps.
