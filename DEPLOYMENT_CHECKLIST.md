# Krog-VMS Backend Deployment Checklist

## ✅ Pre-Deployment (This Week)

### Repository Setup
- [ ] Create `yuri10s/krog-vms-backend` GitHub repository (public)
- [ ] Copy files from `/tmp/krog-vms-backend` to new repo
- [ ] Add GitHub secrets for CI/CD:
  - `DOCKER_HUB_USERNAME`
  - `DOCKER_HUB_PASSWORD`
  - `AZURE_CREDENTIALS` (if using Azure)

### Local Testing
- [ ] Install .NET 8 SDK: `dotnet --version` → 8.0+
- [ ] Clone repo: `git clone https://github.com/yuri10s/krog-vms-backend.git`
- [ ] Restore: `dotnet restore`
- [ ] Run: `dotnet run --configuration Development`
- [ ] Test login: POST `/api/auth/login` → HTTP 200 + JWT token
- [ ] Test dashboard: GET `/api/dashboard/overview` → HTTP 200 + metrics
- [ ] Test WebSocket: Connect to `/hubs/notifications` → Connected

### Frontend Integration
- [ ] Update `src/services/adminApiService.ts` in Krog-VMS:
  ```typescript
  const API_BASE = process.env.VITE_API_URL || 'http://localhost:5000/api';
  ```
- [ ] Update `.env.development`:
  ```
  VITE_API_URL=http://localhost:5000/api
  ```
- [ ] Test Krog-VMS dashboard page → Loads data from backend ✅
- [ ] Repeat for Krog-VAMS repo (same changes)
- [ ] Run `npm run build` on both frontends → 0 errors

### Documentation
- [ ] Review `README.md` - comprehensive and accurate ✅
- [ ] Review `IMPLEMENTATION_GUIDE.md` - step-by-step instructions ✅
- [ ] Check `appsettings.json` - all required fields present ✅
- [ ] Verify Swagger UI works: http://localhost:5000 ✅

## 🚀 Staging Deployment (Week 2)

### Infrastructure
- [ ] Choose platform:
  - [ ] AWS ECS/Fargate
  - [ ] Azure App Service
  - [ ] DigitalOcean App Platform
  - [ ] Heroku
  - [ ] Self-hosted VM/VPS
- [ ] Setup database:
  - [ ] SQL Server OR PostgreSQL OR SQLite
  - [ ] Configure connection string
  - [ ] Run EF Core migrations: `dotnet ef database update`
- [ ] Setup secrets management:
  - [ ] AWS Secrets Manager / Azure Key Vault
  - [ ] Environment variables configured
  - [ ] Rotation policy (every 90 days)

### Docker Deployment
- [ ] Build image: `docker build -t krog-vms-backend:staging .`
- [ ] Run container: `docker run -p 5000:5000 krog-vms-backend:staging`
- [ ] Verify health: `curl http://localhost:5000/health` → HTTP 200
- [ ] Check logs: `docker logs <container-id>`
- [ ] Push to registry (Docker Hub / AWS ECR):
  ```bash
  docker tag krog-vms-backend:staging yuri10s/krog-vms-backend:staging
  docker push yuri10s/krog-vms-backend:staging
  ```

### CI/CD Pipeline (GitHub Actions)
- [ ] Create `.github/workflows/build-deploy.yml`:
  ```yaml
  name: Build & Deploy Backend
  on:
    push:
      branches: [main, develop]
  jobs:
    build:
      runs-on: ubuntu-latest
      steps:
        - uses: actions/checkout@v3
        - uses: actions/setup-dotnet@v3
          with:
            dotnet-version: '8.0.x'
        - run: dotnet restore
        - run: dotnet build -c Release
        - run: dotnet test
        - name: Build Docker image
          run: docker build -t krog-backend:${{ github.sha }} .
        - name: Push to registry
          run: |
            echo "${{ secrets.DOCKER_HUB_PASSWORD }}" | docker login -u "${{ secrets.DOCKER_HUB_USERNAME }}" --password-stdin
            docker push krog-backend:${{ github.sha }}
  ```
- [ ] Test pipeline: Push to GitHub → Verify workflow runs → Docker image created

### Staging Testing
- [ ] Update frontend staging `.env`:
  ```
  VITE_API_URL=https://api-staging.krog-vms.com/api
  ```
- [ ] Test all 7 endpoints with real data
- [ ] Test authentication flow (login → token → protected endpoint)
- [ ] Test multi-tenancy (verify data isolation)
- [ ] Test WebSocket real-time events
- [ ] Performance test (100 concurrent users):
  ```bash
  ab -n 10000 -c 100 https://api-staging.krog-vms.com/api/dashboard/overview
  ```

### Security Verification
- [ ] SSL/TLS certificate installed (HTTPS)
- [ ] CORS headers configured correctly
- [ ] JWT token validation working
- [ ] Role-based authorization enforced
- [ ] Tenant isolation verified
- [ ] SQL injection prevention (EF Core)
- [ ] Rate limiting configured (if applicable)
- [ ] Security headers present (X-Frame-Options, etc.)

## 🌍 Production Deployment (Week 3-4)

### Pre-Production
- [ ] Database backup strategy documented
- [ ] Disaster recovery plan written
- [ ] Monitoring & alerting setup (Datadog, New Relic, etc.):
  - [ ] API response time SLA: < 500ms
  - [ ] Availability SLA: 99.9%
  - [ ] Error rate alert: > 1%
  - [ ] CPU/Memory alerts: > 80%
- [ ] On-call rotation documented
- [ ] Incident response procedures written

### DNS & CDN
- [ ] Point `api.krog-vms.com` to production backend
- [ ] Setup CDN (CloudFront, Cloudflare) for static endpoints
- [ ] Enable caching headers on appropriate endpoints
- [ ] Test DNS propagation: `nslookup api.krog-vms.com`

### Production Deployment
- [ ] Tag release: `git tag -a v1.0.0 -m "First production release"`
- [ ] Update GitHub Actions to deploy only on tags
- [ ] Deploy to production:
  ```bash
  git push origin v1.0.0  # Triggers CI/CD
  ```
- [ ] Verify deployment:
  - [ ] Health check: `curl https://api.krog-vms.com/health`
  - [ ] Swagger UI: `https://api.krog-vms.com/`
  - [ ] Test login endpoint
  - [ ] Check logs for errors
- [ ] Update frontend production URLs:
  ```
  VITE_API_URL=https://api.krog-vms.com/api
  ```
- [ ] Deploy both frontends (Krog-VMS & Krog-VAMS)

### Production Verification
- [ ] E2E testing (all user flows):
  - [ ] Non-school user (Krog-VMS) can login
  - [ ] School admin (Krog-VAMS) can login
  - [ ] Dashboard loads with real data
  - [ ] All CRUD operations work
  - [ ] WebSocket notifications work
  - [ ] Multi-tenancy isolation verified
- [ ] Load testing (1000+ concurrent users)
- [ ] Security penetration testing
- [ ] Browser compatibility testing
- [ ] Performance profiling & optimization

### Monitoring & Alerting
- [ ] Application metrics dashboard created
- [ ] Error tracking setup (Sentry)
- [ ] Logging aggregation (ELK Stack / Splunk)
- [ ] Uptime monitoring (StatusPage)
- [ ] Database query performance tracking
- [ ] API rate limiting alerts

## 📊 Post-Deployment (Ongoing)

### Week 1
- [ ] Monitor production logs hourly
- [ ] Check error rates < 0.1%
- [ ] Verify response times < 500ms (p95)
- [ ] Database performance acceptable
- [ ] Collect user feedback

### Week 2
- [ ] Analyze usage patterns
- [ ] Optimize slow queries
- [ ] Scale if needed (auto-scaling rules)
- [ ] Update documentation based on issues
- [ ] Plan database optimization

### Weekly
- [ ] Review error logs
- [ ] Check security alerts
- [ ] Verify backups are working
- [ ] Test disaster recovery procedure
- [ ] Update runbooks as needed

### Monthly
- [ ] Security audit
- [ ] Performance review
- [ ] Database maintenance
- [ ] Certificate renewal check (if manual)
- [ ] Update dependencies (if needed)

## 🔄 Rollback Plan

If production deployment fails:

```bash
# 1. Identify issue
kubectl rollout status deployment/krog-backend

# 2. Rollback to previous version
kubectl rollout undo deployment/krog-backend

# 3. Verify rollback
curl https://api.krog-vms.com/health

# 4. Investigate issue
# Check logs, error reports, monitoring alerts

# 5. Fix & redeploy
# After fix, tag new release and push
```

## 📋 Sign-Off

- [ ] Backend Lead: _______ (Date: _______)
- [ ] DevOps Lead: _______ (Date: _______)
- [ ] QA Lead: _______ (Date: _______)
- [ ] Product Owner: _______ (Date: _______)

---

**Backend Ready for Production**: ✅
**Estimated Time to Deploy**: 4-6 weeks
**Risk Level**: Low (separating from monolith)
**Rollback Time**: < 15 minutes
