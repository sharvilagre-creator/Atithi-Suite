export interface FirebasePublicConfig {
  apiKey: string;
  authDomain: string;
  projectId: string;
  storageBucket: string;
  messagingSenderId: string;
  appId: string;
  vapidPublicKey: string;
}

export const firebasePublicConfig: FirebasePublicConfig = {
  apiKey: '',
  authDomain: '',
  projectId: '',
  storageBucket: '',
  messagingSenderId: '',
  appId: '',
  vapidPublicKey: '',
};

export const firebaseMessagingEnabled = () =>
  Boolean(firebasePublicConfig.projectId && firebasePublicConfig.messagingSenderId && firebasePublicConfig.appId);
