import { useState } from 'react';
import axios from 'axios';
import type { Investigation } from '../types';

const api = axios.create({
  baseURL: '/api'
});

export const useApi = () => {
  const [loading, setLoading] = useState<boolean>(false);
  const [error, setError] = useState<string | null>(null);

  const startInvestigation = async (evidencePath: string) => {
    setLoading(true);
    setError(null);
    try {
      const response = await api.post('/investigation/start', { evidencePath });
      return response.data;
    } catch (err: any) {
      setError(err.message || 'Failed to start investigation');
      throw err;
    } finally {
      setLoading(false);
    }
  };

  const getInvestigation = async (id: string) => {
    setLoading(true);
    setError(null);
    try {
      const response = await api.get(`/investigation/${id}`);
      return response.data;
    } catch (err: any) {
      setError(err.message || 'Failed to get investigation');
      throw err;
    } finally {
      setLoading(false);
    }
  };

  const getAllInvestigations = async () => {
    setLoading(true);
    setError(null);
    try {
      const response = await api.get('/investigation');
      return response.data;
    } catch (err: any) {
      setError(err.message || 'Failed to get all investigations');
      throw err;
    } finally {
      setLoading(false);
    }
  };

  return { startInvestigation, getInvestigation, getAllInvestigations, loading, error };
};
