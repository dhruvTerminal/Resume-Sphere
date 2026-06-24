# ResumeSphere

ResumeSphere is a resume analysis and job matching platform with three coordinated parts:

- `Resume_Frontend/` - React + Vite UI for resume upload, dashboard, learning hub, and job search.
- `Resume_Backend/ResumeAPI/` - ASP.NET Core 8 API for auth, upload, analysis, jobs, dashboard, and progress tracking.
- `Resume_Backend/ai_service/` - FastAPI service that extracts skills and generates learning guidance.

## Stack

- Frontend: React 18, Vite, Tailwind CSS, Framer Motion, Axios
- Backend: ASP.NET Core 8, Entity Framework Core, PostgreSQL, JWT auth
- AI service: Python FastAPI, spaCy, Pydantic

## Local Setup

1. Create the frontend env file:

```bash
cp Resume_Frontend/.env.example Resume_Frontend/.env
```

2. Create the backend env file:

```bash
cp Resume_Backend/ResumeAPI/.env.example Resume_Backend/ResumeAPI/.env
```

3. Set these values before starting the backend:

- `ConnectionStrings__DefaultConnection`
- `AppSettings__Token`
- `AiService__BaseUrl`
- `EmailConfiguration__SenderEmail`
- `EmailConfiguration__SenderPassword`
- `Adzuna__AppId`
- `Adzuna__AppKey`

4. Start PostgreSQL.

5. Run the backend:

```bash
cd Resume_Backend/ResumeAPI
dotnet run
```

6. Run the AI service:

```bash
cd Resume_Backend/ai_service
python -m uvicorn main:app --reload --host 0.0.0.0 --port 8000
```

7. Run the frontend:

```bash
cd Resume_Frontend
npm install
npm run dev
```

## What Works

- Authenticated resume upload for PDF and DOCX files
- Resume parsing and skill extraction
- AI-driven analysis and learning-plan generation
- Dashboard summaries and analysis history
- Live job search through Adzuna when credentials are configured
- Learning progress tracking

## Notes

- The repository no longer stores real secrets in tracked config.
- Generated build output, local node modules, and environment files should stay untracked.
- The frontend API base URL defaults to `http://localhost:5000/api`.

## Application Preview

### Authentication Flow
<video src="https://github.com/dhruvTerminal/Resume-Sphere/raw/main/assets/videos/auth-flow.mp4" width="100%" controls="controls"></video>

### Landing Page & Features
<video src="https://github.com/dhruvTerminal/Resume-Sphere/raw/main/assets/videos/landing-page.mp4" width="100%" controls="controls"></video>
# ResumeSphere

ResumeSphere is a resume analysis and job matching platform with three coordinated parts:

- `Resume_Frontend/` - React + Vite UI for resume upload, dashboard, learning hub, and job search.
- `Resume_Backend/ResumeAPI/` - ASP.NET Core 8 API for auth, upload, analysis, jobs, dashboard, and progress tracking.
- `Resume_Backend/ai_service/` - FastAPI service that extracts skills and generates learning guidance.

## Stack

- Frontend: React 18, Vite, Tailwind CSS, Framer Motion, Axios
- Backend: ASP.NET Core 8, Entity Framework Core, PostgreSQL, JWT auth
- AI service: Python FastAPI, spaCy, Pydantic

## Local Setup

1. Create the frontend env file:

```bash
cp Resume_Frontend/.env.example Resume_Frontend/.env
```

2. Create the backend env file:

```bash
cp Resume_Backend/ResumeAPI/.env.example Resume_Backend/ResumeAPI/.env
```

3. Set these values before starting the backend:

- `ConnectionStrings__DefaultConnection`
- `AppSettings__Token`
- `AiService__BaseUrl`
- `EmailConfiguration__SenderEmail`
- `EmailConfiguration__SenderPassword`
- `Adzuna__AppId`
- `Adzuna__AppKey`

4. Start PostgreSQL.

5. Run the backend:

```bash
cd Resume_Backend/ResumeAPI
dotnet run
```

6. Run the AI service:

```bash
cd Resume_Backend/ai_service
python -m uvicorn main:app --reload --host 0.0.0.0 --port 8000
```

7. Run the frontend:

```bash
cd Resume_Frontend
npm install
npm run dev
```

## What Works

- Authenticated resume upload for PDF and DOCX files
- Resume parsing and skill extraction
- AI-driven analysis and learning-plan generation
- Dashboard summaries and analysis history
- Live job search through Adzuna when credentials are configured
- Learning progress tracking

## Notes

- The repository no longer stores real secrets in tracked config.
- Generated build output, local node modules, and environment files should stay untracked.
- The frontend API base URL defaults to `http://localhost:5000/api`.

## Application Preview
	
	### Authentication Flow
	<video src="https://github.com/dhruvTerminal/Resume-Sphere/raw/main/assets/videos/auth-flow.mp4" width="100%" controls="controls"></video>
	
	### Landing Page & Features
	<video src="https://github.com/dhruvTerminal/Resume-Sphere/raw/main/assets/videos/landing-page.mp4" width="100%" controls="controls"></video>
Footer
