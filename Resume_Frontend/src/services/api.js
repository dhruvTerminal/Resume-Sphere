import axios from 'axios';

const DEFAULT_API_BASE_URL = 'http://localhost:5000/api';

export const getApiBaseUrl = () => {
  const configuredBaseUrl = import.meta.env.VITE_API_URL?.trim();

  if (!configuredBaseUrl) {
    return DEFAULT_API_BASE_URL;
  }

  return configuredBaseUrl.endsWith('/')
    ? configuredBaseUrl.slice(0, -1)
    : configuredBaseUrl;
};

const api = axios.create({
  baseURL: getApiBaseUrl(),
});

api.interceptors.request.use(
  (config) => {
    const token = localStorage.getItem('token');
    if (token) {
      config.headers.Authorization = `Bearer ${token}`;
    }
    return config;
  },
  (error) => Promise.reject(error)
);

api.interceptors.response.use(
  (response) => response,
  (error) => {
    if (error.response?.status === 401) {
      localStorage.removeItem('token');
      localStorage.removeItem('user');

      if (window.location.pathname !== '/login') {
        const redirect = `${window.location.pathname}${window.location.search}`;
        window.location.href = `/login?redirect=${encodeURIComponent(redirect)}`;
      }
    }

    return Promise.reject(error);
  }
);

export const uploadResume = async (file) => {
  const formData = new FormData();
  formData.append('file', file);

  return api.post('/resume/upload', formData, {
    headers: {
      'Content-Type': 'multipart/form-data',
    },
  });
};

export const getResourcesForSkill = async (skill) => {
  if (skill) {
    return api.get(`/resources/${encodeURIComponent(skill)}`);
  }

  return api.get('/resources/supported-skills');
};

export const getLearningPlan = async (analysisId) => api.get(`/learning-plan/${analysisId}`);
export const updateProgress = async (data) => api.post('/progress/update', data);
export const loginUser = async (email, password) => api.post('/auth/login', { email, password });
export const registerUser = async (userData) => api.post('/auth/register', userData);
export const sendOtp = async (email) => api.post('/auth/send-otp', { email });
export const verifyOtp = async (email, otp, newPassword) => api.post('/auth/verify-otp', { email, otp, newPassword });
export const runAnalysis = async (payload) => api.post('/analysis/run', payload);
export const getAnalysis = async (id) => api.get(`/analysis/${id}`);
export const getAnalysisHistory = async () => api.get('/analysis/history');
export const deleteAnalysis = async (id) => api.delete(`/analysis/${id}`);
export const getDashboardSummary = async () => api.get('/dashboard/summary');
export const searchJobs = async (query, category) => api.get('/jobs/search', { params: { q: query, category } });
export const getCompanies = async (category) => api.get('/companies', { params: { category } });
export const getCompanyDetails = async (name) => api.get(`/companies/${encodeURIComponent(name)}`);
export const getApplications = async () => (await api.get('/applications')).data;
export const updateApplicationStatus = async (id, status) =>
  (await api.patch(`/applications/${id}/status`, { status })).data;

export async function getApplicationStats() {
  const apps = await getApplications();

  const total = apps.length;
  const oneWeekAgo = new Date();
  oneWeekAgo.setDate(oneWeekAgo.getDate() - 7);

  const thisWeek = apps.filter((app) => new Date(app.appliedAt) > oneWeekAgo).length;
  const totalScore = apps.reduce((sum, app) => sum + Number(app.matchScore || 0), 0);
  const avgScore = total > 0 ? (totalScore / total).toFixed(1) : 0;
  const interviewsScheduled = apps.filter((app) => app.status === 'InterviewScheduled').length;

  return {
    total,
    thisWeek,
    avgScore,
    interviewsScheduled,
  };
}

export default api;
