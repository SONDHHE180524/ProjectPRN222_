# TV6 demo checklist

## 1. CI/CD

```powershell
dotnet build CloneEbay.Admin.sln
dotnet test tests\CloneEbay.Admin.Tests\CloneEbay.Admin.Tests.csproj
```

GitHub Actions: vào tab **Actions**, workflow **CI/CD** phải xanh.

## 2. Docker + Nginx

```powershell
cd deploy
docker compose up -d --build
curl http://localhost/health
```

Dừng 1 web để chứng minh load balance vẫn sống:

```powershell
docker stop projectprn222_admin-web-1
curl http://localhost/health
```

## 3. Rate limiting / JMeter

```powershell
jmeter -n -t deploy\jmeter\Admin_Load_And_Security_Test.jmx -l deploy\jmeter\results.jtl -e -o deploy\jmeter\report
```

Kết quả mong đợi:

- Load test `/health` và `/Account/Login`: error thấp.
- Security test spam login: **có ít nhất một response `429`** sau khi vượt ngưỡng 10 request/phút. Các request đầu trước ngưỡng vẫn có thể trả 200/302 — assertion `429` được để chế độ `ignore_status` nên không làm đỏ oan sampler. Xem rõ mã response trong Summary Report/Aggregate Report.

## 4. Kubernetes zero downtime

```powershell
kubectl apply -f deploy/k8s/
while ($true) { curl http://<SERVICE_IP>/health }
kubectl set image deployment/cloneebay-admin-web web=<IMAGE>:v2
```

Không được có request nào fail trong lúc rolling update.

## 5. Ghi hình

- [ ] CI xanh + unit test passed.
- [ ] `/health` qua Nginx.
- [ ] JMeter summary (raph response time + 429).
- [ ] K8s rolling update không downtime.
