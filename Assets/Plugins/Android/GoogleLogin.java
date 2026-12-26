package com.ohsang.play.haedamho;

import android.app.Activity;
import android.os.CancellationSignal;
import androidx.credentials.Credential;
import androidx.credentials.CredentialManager;
import androidx.credentials.CredentialManagerCallback;
import androidx.credentials.CustomCredential;
import androidx.credentials.GetCredentialRequest;
import androidx.credentials.GetCredentialResponse;
import androidx.credentials.exceptions.GetCredentialCancellationException;
import androidx.credentials.exceptions.GetCredentialException;
import com.google.android.libraries.identity.googleid.GetSignInWithGoogleOption;
import com.google.android.libraries.identity.googleid.GoogleIdTokenCredential;
import com.unity3d.player.UnityPlayer;

/** 구글 로그인 창을 열고, 받은 토큰을 게임(Login.cs)으로 보낸다. */
public final class GoogleLogin {
    private GoogleLogin() {}

    public static void open(final Activity activity, final String webClientId, final String target) {
        activity.runOnUiThread(() -> {
            try {
                GetCredentialRequest request = new GetCredentialRequest.Builder()
                    .addCredentialOption(new GetSignInWithGoogleOption.Builder(webClientId).build()).build();
                CredentialManager.create(activity).getCredentialAsync(activity, request, new CancellationSignal(), activity::runOnUiThread,
                    new CredentialManagerCallback<GetCredentialResponse, GetCredentialException>() {
                        @Override public void onResult(GetCredentialResponse result) {
                            try {
                                Credential c = result.getCredential();
                                if (c instanceof CustomCredential && GoogleIdTokenCredential.TYPE_GOOGLE_ID_TOKEN_CREDENTIAL.equals(c.getType()))
                                    send(target, "OnToken", GoogleIdTokenCredential.createFrom(c.getData()).getIdToken());
                                else send(target, "OnFail", "type");
                            } catch (Exception e) { send(target, "OnFail", e.getClass().getSimpleName()); }
                        }
                        @Override public void onError(GetCredentialException e) {
                            send(target, "OnFail", e instanceof GetCredentialCancellationException ? "cancel" : e.getClass().getSimpleName() + " " + e.getMessage());
                        }
                    });
            } catch (Exception e) { send(target, "OnFail", e.getClass().getSimpleName()); }
        });
    }

    private static void send(String target, String method, String value) { UnityPlayer.UnitySendMessage(target, method, value == null ? "" : value); }
}
