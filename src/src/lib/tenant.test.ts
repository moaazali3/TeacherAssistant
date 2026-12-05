
import { describe, it, expect } from 'vitest';
import { getSubdomainSlug, getPathSlug } from './tenant';

describe('getSubdomainSlug', () => {
  it('returns null for localhost', () => {
    expect(getSubdomainSlug('localhost')).toBeNull();
  });

  it('extracts the slug from a localhost subdomain', () => {
    expect(getSubdomainSlug('ahmed.localhost')).toBe('ahmed');
  });

  it('returns null for www.localhost', () => {
    expect(getSubdomainSlug('www.localhost')).toBeNull();
  });

  it('returns null for an IP address', () => {
    expect(getSubdomainSlug('127.0.0.1')).toBeNull();
  });

  it('extracts the slug from a custom domain', () => {
    expect(getSubdomainSlug('demo.mysaas.com')).toBe('demo');
  });

  it('returns null for www custom domains', () => {
    expect(getSubdomainSlug('www.mysaas.com')).toBeNull();
  });
});

describe('getPathSlug', () => {
  it('returns null for the root path', () => {
    expect(getPathSlug('/')).toBeNull();
  });

  it('extracts the tenant slug from a tenant path', () => {
    expect(getPathSlug('/t/ahmed')).toBe('ahmed');
  });

  it('extracts the tenant slug from nested tenant paths', () => {
    expect(getPathSlug('/t/ahmed/login')).toBe('ahmed');
  });

  it('returns null for paths without a tenant prefix', () => {
    expect(getPathSlug('/subjects/123')).toBeNull();
  });
});
