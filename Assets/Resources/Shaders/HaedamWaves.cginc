// 자동으로 만든 파일. 큰 파도 7개는 물을 실제로 움직이고 나머지는 물결 무늬다.
void WavesBig(float2 q, float ds, inout float h, inout float2 g)
{
    { float p = dot(float2(0.8525, 0.5227), q) * 0.3400 - _HTime * 1.3690; float e = exp(sin(p) - 1.0); float k = 1.0 - smoothstep(220.6, 1000.0, ds); h += 0.20294 * (e - 0.46) * k; g += float2(0.8525, 0.5227) * (0.06900 * e * cos(p) * k); }
    { float p = dot(float2(0.3694, 0.9293), q) * 0.4199 - _HTime * 1.5214; float e = exp(sin(p) - 1.0); float k = 1.0 - smoothstep(178.6, 809.7, ds); h += 0.16432 * (e - 0.46) * k; g += float2(0.3694, 0.9293) * (0.06900 * e * cos(p) * k); }
    { float p = dot(float2(0.9224, -0.3862), q) * 0.5186 - _HTime * 1.6908; float e = exp(sin(p) - 1.0); float k = 1.0 - smoothstep(144.6, 655.6, ds); h += 0.17741 * (e - 0.46) * k; g += float2(0.9224, -0.3862) * (0.09200 * e * cos(p) * k); }
    { float p = dot(float2(0.2653, 0.9642), q) * 0.6404 - _HTime * 1.8789; float e = exp(sin(p) - 1.0); float k = 1.0 - smoothstep(117.1, 530.9, ds); h += 0.14365 * (e - 0.46) * k; g += float2(0.2653, 0.9642) * (0.09200 * e * cos(p) * k); }
    { float p = dot(float2(0.9256, 0.3785), q) * 0.7909 - _HTime * 2.0881; float e = exp(sin(p) - 1.0); float k = 1.0 - smoothstep(94.8, 429.9, ds); h += 0.11632 * (e - 0.46) * k; g += float2(0.9256, 0.3785) * (0.09200 * e * cos(p) * k); }
    { float p = dot(float2(0.9993, 0.0362), q) * 0.9768 - _HTime * 2.3205; float e = exp(sin(p) - 1.0); float k = 1.0 - smoothstep(76.8, 348.1, ds); h += 0.09418 * (e - 0.46) * k; g += float2(0.9993, 0.0362) * (0.09200 * e * cos(p) * k); }
    { float p = dot(float2(0.1018, 0.9948), q) * 1.2064 - _HTime * 2.5788; float e = exp(sin(p) - 1.0); float k = 1.0 - smoothstep(62.2, 281.8, ds); h += 0.07626 * (e - 0.46) * k; g += float2(0.1018, 0.9948) * (0.09200 * e * cos(p) * k); }
}
void WavesMid(float2 q, float ds, inout float h, inout float2 g)
{
    { float p = dot(float2(-0.1775, -0.9841), q) * 1.4899 - _HTime * 2.8658; float e = exp(sin(p) - 1.0); float k = 1.0 - smoothstep(50.3, 228.2, ds); h += 0.06175 * (e - 0.46) * k; g += float2(-0.1775, -0.9841) * (0.09200 * e * cos(p) * k); }
    { float p = dot(float2(0.1472, 0.9891), q) * 1.8400 - _HTime * 3.1848; float e = exp(sin(p) - 1.0); float k = 1.0 - smoothstep(40.8, 184.8, ds); h += 0.05000 * (e - 0.46) * k; g += float2(0.1472, 0.9891) * (0.09200 * e * cos(p) * k); }
    { float p = dot(float2(0.0080, 1.0000), q) * 2.2724 - _HTime * 3.5393; float e = exp(sin(p) - 1.0); float k = 1.0 - smoothstep(33.0, 149.6, ds); h += 0.04049 * (e - 0.46) * k; g += float2(0.0080, 1.0000) * (0.09200 * e * cos(p) * k); }
    { float p = dot(float2(-0.2422, -0.9702), q) * 2.8064 - _HTime * 3.9332; float e = exp(sin(p) - 1.0); float k = 1.0 - smoothstep(26.7, 121.2, ds); h += 0.03278 * (e - 0.46) * k; g += float2(-0.2422, -0.9702) * (0.09200 * e * cos(p) * k); }
    { float p = dot(float2(-0.9929, 0.1189), q) * 3.4659 - _HTime * 4.3710; float e = exp(sin(p) - 1.0); float k = 1.0 - smoothstep(21.6, 98.1, ds); h += 0.02654 * (e - 0.46) * k; g += float2(-0.9929, 0.1189) * (0.09200 * e * cos(p) * k); }
    { float p = dot(float2(0.7468, -0.6651), q) * 4.2804 - _HTime * 4.8575; float e = exp(sin(p) - 1.0); float k = 1.0 - smoothstep(17.5, 79.4, ds); h += 0.02149 * (e - 0.46) * k; g += float2(0.7468, -0.6651) * (0.09200 * e * cos(p) * k); }
    { float p = dot(float2(0.9992, -0.0400), q) * 5.2863 - _HTime * 5.3982; float e = exp(sin(p) - 1.0); float k = 1.0 - smoothstep(14.2, 64.3, ds); h += 0.01740 * (e - 0.46) * k; g += float2(0.9992, -0.0400) * (0.09200 * e * cos(p) * k); }
    { float p = dot(float2(-0.9028, 0.4302), q) * 6.5285 - _HTime * 5.9990; float e = exp(sin(p) - 1.0); float k = 1.0 - smoothstep(11.5, 52.1, ds); h += 0.01409 * (e - 0.46) * k; g += float2(-0.9028, 0.4302) * (0.09200 * e * cos(p) * k); }
}
void WavesFine(float2 q, float ds, inout float h, inout float2 g)
{
    { float p = dot(float2(-0.4373, -0.8993), q) * 8.0628 - _HTime * 6.6668; float e = exp(sin(p) - 1.0); float k = 1.0 - smoothstep(9.3, 42.2, ds); h += 0.01141 * (e - 0.46) * k; g += float2(-0.4373, -0.8993) * (0.09200 * e * cos(p) * k); }
    { float p = dot(float2(-0.5842, 0.8116), q) * 9.9575 - _HTime * 7.4088; float e = exp(sin(p) - 1.0); float k = 1.0 - smoothstep(7.5, 34.1, ds); h += 0.00924 * (e - 0.46) * k; g += float2(-0.5842, 0.8116) * (0.09200 * e * cos(p) * k); }
    { float p = dot(float2(0.7649, 0.6442), q) * 12.2975 - _HTime * 8.2335; float e = exp(sin(p) - 1.0); float k = 1.0 - smoothstep(6.1, 27.6, ds); h += 0.00748 * (e - 0.46) * k; g += float2(0.7649, 0.6442) * (0.09200 * e * cos(p) * k); }
    { float p = dot(float2(0.2524, -0.9676), q) * 15.1874 - _HTime * 9.1499; float e = exp(sin(p) - 1.0); float k = 1.0 - smoothstep(4.9, 22.4, ds); h += 0.00606 * (e - 0.46) * k; g += float2(0.2524, -0.9676) * (0.09200 * e * cos(p) * k); }
    { float p = dot(float2(-1.0000, -0.0074), q) * 18.7565 - _HTime * 10.1683; float e = exp(sin(p) - 1.0); float k = 1.0 - smoothstep(4.0, 18.1, ds); h += 0.00490 * (e - 0.46) * k; g += float2(-1.0000, -0.0074) * (0.09200 * e * cos(p) * k); }
    { float p = dot(float2(0.1564, -0.9877), q) * 23.1642 - _HTime * 11.3001; float e = exp(sin(p) - 1.0); float k = 1.0 - smoothstep(3.2, 14.7, ds); h += 0.00397 * (e - 0.46) * k; g += float2(0.1564, -0.9877) * (0.09200 * e * cos(p) * k); }
    { float p = dot(float2(0.6641, 0.7476), q) * 28.6078 - _HTime * 12.5579; float e = exp(sin(p) - 1.0); float k = 1.0 - smoothstep(2.6, 11.9, ds); h += 0.00322 * (e - 0.46) * k; g += float2(0.6641, 0.7476) * (0.09200 * e * cos(p) * k); }
    { float p = dot(float2(-0.4873, 0.8732), q) * 35.3307 - _HTime * 13.9557; float e = exp(sin(p) - 1.0); float k = 1.0 - smoothstep(2.1, 9.6, ds); h += 0.00260 * (e - 0.46) * k; g += float2(-0.4873, 0.8732) * (0.09200 * e * cos(p) * k); }
    { float p = dot(float2(-0.4149, -0.9099), q) * 43.6334 - _HTime * 15.5090; float e = exp(sin(p) - 1.0); float k = 1.0 - smoothstep(1.7, 7.8, ds); h += 0.00211 * (e - 0.46) * k; g += float2(-0.4149, -0.9099) * (0.09200 * e * cos(p) * k); }
    { float p = dot(float2(-0.9337, 0.3581), q) * 53.8872 - _HTime * 17.2352; float e = exp(sin(p) - 1.0); float k = 1.0 - smoothstep(1.4, 6.3, ds); h += 0.00171 * (e - 0.46) * k; g += float2(-0.9337, 0.3581) * (0.09200 * e * cos(p) * k); }
    { float p = dot(float2(0.9838, -0.1794), q) * 66.5507 - _HTime * 19.1536; float e = exp(sin(p) - 1.0); float k = 1.0 - smoothstep(1.1, 5.1, ds); h += 0.00138 * (e - 0.46) * k; g += float2(0.9838, -0.1794) * (0.09200 * e * cos(p) * k); }
}
